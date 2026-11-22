/* global __dirname */
const fs = require('node:fs');
const path = require('node:path');
const { DatabaseSync } = require('node:sqlite');
const { SINDH_PHYSICS_CHAPTERS } = require('../src/data/physicsTopics.ts');

function createLocalStore(filename = process.env.PHYXARA_DB_PATH || path.join(__dirname, 'data', 'learning.sqlite')) {
  fs.mkdirSync(path.dirname(filename), { recursive: true });
  const db = new DatabaseSync(filename);
  db.exec(`PRAGMA journal_mode = WAL;
    CREATE TABLE IF NOT EXISTS preferences (user_id TEXT PRIMARY KEY, value TEXT NOT NULL);
    CREATE TABLE IF NOT EXISTS learning_events (
      user_id TEXT NOT NULL, event_id TEXT NOT NULL, kind TEXT NOT NULL, target TEXT NOT NULL,
      correct INTEGER NOT NULL DEFAULT 0, total INTEGER NOT NULL DEFAULT 0, occurred_at TEXT NOT NULL,
      PRIMARY KEY(user_id, event_id));
    CREATE TABLE IF NOT EXISTS achievements (user_id TEXT NOT NULL, id TEXT NOT NULL, PRIMARY KEY(user_id,id));
    CREATE TABLE IF NOT EXISTS practical_events (
      user_id TEXT NOT NULL, practical_number INTEGER NOT NULL, event_id TEXT NOT NULL,
      kind TEXT NOT NULL, payload TEXT NOT NULL, occurred_at TEXT NOT NULL,
      PRIMARY KEY(user_id,event_id));
    CREATE TABLE IF NOT EXISTS notification_reads (
      user_id TEXT NOT NULL, notification_id TEXT NOT NULL, read_at TEXT NOT NULL,
      PRIMARY KEY(user_id,notification_id));
    CREATE TABLE IF NOT EXISTS notification_dismissals (
      user_id TEXT NOT NULL, notification_id TEXT NOT NULL, dismissed_at TEXT NOT NULL,
      PRIMARY KEY(user_id,notification_id));
    CREATE INDEX IF NOT EXISTS practical_user_number ON practical_events(user_id, practical_number, occurred_at DESC);`);
  const defaults = { classLevel: 'Class 9', timeZone: 'Asia/Karachi', reminders: false };
  const getPreferences = user => ({ ...defaults, ...JSON.parse(db.prepare('SELECT value FROM preferences WHERE user_id = ?').get(user)?.value || '{}') });
  return {
    kind: 'local',
    close: () => db.close(),
    health: () => db.prepare('SELECT 1 AS ok').get().ok === 1,
    getTopic: id => SINDH_PHYSICS_CHAPTERS.find(topic => topic.id === id),
    getTopics: () => SINDH_PHYSICS_CHAPTERS,
    getPreferences,
    savePreferences(user, patch) {
      const value = { ...getPreferences(user), ...patch };
      db.prepare('INSERT INTO preferences(user_id,value) VALUES (?,?) ON CONFLICT(user_id) DO UPDATE SET value=excluded.value').run(user, JSON.stringify(value));
      return value;
    },
    getLearningEvents: user => db.prepare('SELECT kind,target,correct,total,occurred_at FROM learning_events WHERE user_id=? ORDER BY occurred_at DESC,event_id DESC').all(user).map(row => ({ ...row, occurred_at: new Date(row.occurred_at) })),
    getAchievements: user => new Set(db.prepare('SELECT id FROM achievements WHERE user_id=?').all(user).map(row => row.id)),
    getNotificationEvents(user) {
      const learning = db.prepare(`SELECT 'learning' AS source,event_id,kind,target,correct,total,occurred_at
        FROM learning_events WHERE user_id=? AND kind IN ('topic_complete','quiz','scan')
        ORDER BY occurred_at DESC LIMIT 200`).all(user);
      const practical = db.prepare(`SELECT 'practical' AS source,event_id,kind,practical_number,occurred_at
        FROM practical_events WHERE user_id=? AND kind <> 'bookmark'
        ORDER BY occurred_at DESC LIMIT 200`).all(user);
      const reads = new Map(db.prepare('SELECT notification_id,read_at FROM notification_reads WHERE user_id=?').all(user)
        .map(row => [row.notification_id, row.read_at]));
      const dismissed = new Set(db.prepare('SELECT notification_id FROM notification_dismissals WHERE user_id=?').all(user)
        .map(row => row.notification_id));
      return [...learning, ...practical].map(row => ({ ...row,
        read_at: reads.get(row.source + ':' + row.event_id),
        dismissed: dismissed.has(row.source + ':' + row.event_id) }));
    },
    markNotificationRead(user, id) {
      db.prepare('INSERT OR IGNORE INTO notification_reads(user_id,notification_id,read_at) VALUES (?,?,?)')
        .run(user, id, new Date().toISOString());
    },
    dismissNotification(user, id) {
      db.prepare('INSERT OR IGNORE INTO notification_dismissals(user_id,notification_id,dismissed_at) VALUES (?,?,?)')
        .run(user, id, new Date().toISOString());
    },
    saveLearningEvent(user, event) {
      db.exec('BEGIN IMMEDIATE');
      try {
        db.prepare('INSERT OR IGNORE INTO learning_events(user_id,event_id,kind,target,correct,total,occurred_at) VALUES (?,?,?,?,?,?,?)').run(user, event.eventId, event.kind, event.target, event.correct, event.total, event.occurredAt.toISOString());
        const { summarize } = require('./learning');
        const progress = summarize(this.getLearningEvents(user), this.getAchievements(user), getPreferences(user).timeZone, SINDH_PHYSICS_CHAPTERS.length);
        const insert = db.prepare('INSERT OR IGNORE INTO achievements(user_id,id) VALUES (?,?)');
        for (const item of progress.achievements) if (item.unlocked) insert.run(user, item.id);
        db.exec('COMMIT');
        return progress;
      } catch (error) { db.exec('ROLLBACK'); throw error; }
    },
    savePracticalEvent(user, number, eventId, kind, payload, occurredAt) {
      db.prepare('INSERT OR IGNORE INTO practical_events(user_id,practical_number,event_id,kind,payload,occurred_at) VALUES (?,?,?,?,?,?)').run(user, number, eventId, kind, JSON.stringify(payload), occurredAt.toISOString());
      const saved = db.prepare('SELECT practical_number,kind,payload FROM practical_events WHERE user_id=? AND event_id=?').get(user, eventId);
      return { practical_number: saved.practical_number, kind: saved.kind, payload: JSON.parse(saved.payload) };
    },
    getPracticalState(user, number, timeZone) {
      const rows = db.prepare('SELECT event_id,kind,payload,occurred_at FROM practical_events WHERE user_id=? AND practical_number=? ORDER BY occurred_at DESC,event_id DESC').all(user, number).map(row => ({ ...row, payload: JSON.parse(row.payload) }));
      const latest = {};
      const attempts = [];
      let count = 0, correct = 0, answered = 0, perfectQuiz = false;
      const days = new Set();
      const date = new Intl.DateTimeFormat('en-CA', { timeZone, year: 'numeric', month: '2-digit', day: '2-digit' });
      for (const row of rows) {
        if (row.kind !== 'quiz' && !(row.kind in latest)) latest[row.kind] = row.payload;
        if (row.kind !== 'bookmark') days.add(date.format(new Date(row.occurred_at)));
        if (row.kind === 'quiz') {
          count++; correct += row.payload.score;
          answered += row.payload.answers.filter(answer => answer !== null).length;
          perfectQuiz ||= row.payload.total > 0 && row.payload.score === row.payload.total;
          if (attempts.length < 25) attempts.push({ ...row.payload, id: row.event_id, createdAt: row.occurred_at });
        }
      }
      return { learned: Boolean(latest.learn), viewed: Boolean(latest.view), calculated: Boolean(latest.calculation),
        bookmarked: latest.bookmark?.bookmarked ?? false, perfectQuiz, quizTotals: { count, correct, answered },
        activityDays: [...days], timeZone, attempts };
    },
  };
}
module.exports = { createLocalStore };
