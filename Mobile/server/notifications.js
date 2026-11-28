const { SINDH_PHYSICS_CHAPTERS } = require('../src/data/physicsTopics.ts');
const { class9Labs } = require('../src/data/class9Labs.ts');

function formatNotification(row) {
  if (row.dismissed) return null;
  const occurredAt = new Date(row.occurred_at).toISOString();
  if (row.source === 'practical') {
    const number = Number(row.practical_number);
    const lab = class9Labs[number - 1];
    if (!lab || row.kind === 'bookmark') return null;
    const action = { learn: 'Lesson completed', view: '3D model explored', calculation: 'Calculation completed', quiz: 'Practical quiz completed' }[row.kind];
    if (!action) return null;
    return { id: 'practical:' + row.event_id, title: action, body: lab.title,
      occurredAt, destination: 'practical', number, read: Boolean(row.read_at) };
  }
  if (row.kind === 'topic_complete') {
    const chapter = SINDH_PHYSICS_CHAPTERS.find(item => item.id === row.target);
    if (!chapter) return null;
    return { id: 'learning:' + row.event_id, title: 'Chapter completed', body: chapter.title,
      occurredAt, destination: 'chapter', chapterId: chapter.id, read: Boolean(row.read_at) };
  }
  if (row.kind === 'quiz') return { id: 'learning:' + row.event_id, title: 'Quiz completed',
    body: `${row.correct} of ${row.total} answers correct`, occurredAt, destination: 'progress', read: Boolean(row.read_at) };
  if (row.kind === 'scan') return { id: 'learning:' + row.event_id, title: '3D model explored',
    body: 'View your learning progress', occurredAt, destination: 'progress', read: Boolean(row.read_at) };
  return null;
}

async function getNotifications(db, user) {
  let rows;
  if (db.kind === 'local') rows = db.getNotificationEvents(user);
  else {
    const [learning, practical, read, dismissed] = await Promise.all([
      db.query(`SELECT 'learning' AS source, event_id, kind, target, correct, total, occurred_at
        FROM learning_events WHERE user_id=$1 AND kind IN ('topic_complete','quiz','scan')
        ORDER BY occurred_at DESC LIMIT 200`, [user]),
      db.query(`SELECT 'practical' AS source, event_id, kind, practical_number, occurred_at
        FROM practical_events WHERE user_id=$1 AND kind <> 'bookmark'
        ORDER BY occurred_at DESC LIMIT 200`, [user]),
      db.query('SELECT notification_id, read_at FROM learning_notification_reads WHERE user_id=$1', [user]),
      db.query('SELECT notification_id FROM learning_notification_dismissals WHERE user_id=$1', [user]),
    ]);
    const readMap = new Map(read.rows.map(item => [item.notification_id, item.read_at]));
    const dismissedIds = new Set(dismissed.rows.map(item => item.notification_id));
    rows = [...learning.rows, ...practical.rows].map(row => ({ ...row,
      read_at: readMap.get(row.source + ':' + row.event_id),
      dismissed: dismissedIds.has(row.source + ':' + row.event_id) }));
  }
  const notifications = rows.map(formatNotification).filter(Boolean)
    .sort((a, b) => b.occurredAt.localeCompare(a.occurredAt) || b.id.localeCompare(a.id)).slice(0, 50);
  return { notifications, unreadCount: notifications.filter(item => !item.read).length };
}

async function markNotificationRead(db, user, id) {
  const { notifications } = await getNotifications(db, user);
  if (!notifications.some(item => item.id === id)) return false;
  if (db.kind === 'local') db.markNotificationRead(user, id);
  else await db.query(`INSERT INTO learning_notification_reads(user_id,notification_id,read_at) VALUES ($1,$2,now())
    ON CONFLICT(user_id,notification_id) DO NOTHING`, [user, id]);
  return true;
}

async function dismissNotification(db, user, id) {
  const { notifications } = await getNotifications(db, user);
  if (!notifications.some(item => item.id === id)) return false;
  if (db.kind === 'local') db.dismissNotification(user, id);
  else await db.query(`INSERT INTO learning_notification_dismissals(user_id,notification_id,dismissed_at) VALUES ($1,$2,now())
    ON CONFLICT(user_id,notification_id) DO NOTHING`, [user, id]);
  return true;
}

module.exports = { formatNotification, getNotifications, markNotificationRead, dismissNotification };
