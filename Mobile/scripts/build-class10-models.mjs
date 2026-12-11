// Procedural, offline Three.js apparatus for the twelve Class X journal experiments.
// Run from Mobile: node scripts/build-class10-models.mjs
import * as THREE from 'three';
import { GLTFExporter } from 'three/addons/exporters/GLTFExporter.js';
import { mkdir, writeFile } from 'node:fs/promises';
import { fileURLToPath } from 'node:url';
import path from 'node:path';

// GLTFExporter uses browser FileReader for its binary blob in Node.
if (!globalThis.FileReader) globalThis.FileReader = class {
  readAsArrayBuffer(blob) { blob.arrayBuffer().then(data => { this.result = data; this.onloadend?.(); }).catch(error => this.onerror?.(error)); }
  readAsDataURL(blob) { blob.arrayBuffer().then(data => { this.result = `data:${blob.type};base64,${Buffer.from(data).toString('base64')}`; this.onloadend?.(); }).catch(error => this.onerror?.(error)); }
};

const output = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../assets/class10/three');
const mobileOnly = process.argv.includes('--mobile-only');
let mobile = false;
const detail = (full, reduced) => mobile ? reduced : full;
const material = (color, metalness = 0, roughness = 0.65, opacity = 1) =>
  new THREE.MeshStandardMaterial({ color, metalness, roughness, transparent: opacity < 1, opacity, side: THREE.DoubleSide });
const M = {
  wood: material('#a9663b', 0, .75), paper: material('#f5f4eb', 0, .95),
  steel: material('#8da4b7', .75, .28), dark: material('#243348', .15, .65),
  red: material('#dc4d48', .05, .4), black: material('#1b2636', .1, .58),
  gold: material('#e1b852', .55, .28), glass: material('#74dfff', .05, .1, .27),
  blue: material('#1485e3', .05, .5), water: material('#56c5ea', .05, .18, .55),
  green: material('#38c477', .05, .5), copper: material('#bd784e', .7, .25),
};
function mesh(parent, geometry, mat, x=0, y=0, z=0, name='') {
  const item = new THREE.Mesh(geometry, mat); item.position.set(x,y,z); item.name=name;
  parent.add(item); return item;
}
function box(p, w,h,d, mat, x=0,y=0,z=0, name='') { return mesh(p,new THREE.BoxGeometry(w,h,d),mat,x,y,z,name); }
function cylinder(p,r,h,mat,x=0,y=0,z=0,segments=24) { return mesh(p,new THREE.CylinderGeometry(r,r,h,detail(segments,Math.min(segments,10))),mat,x,y,z); }
function sphere(p,r,mat,x=0,y=0,z=0) { return mesh(p,new THREE.SphereGeometry(r,detail(12,8),detail(8,5)),mat,x,y,z); }
function rod(p,a,b,r,mat,name='') {
  const start=new THREE.Vector3(...a),end=new THREE.Vector3(...b),mid=start.clone().add(end).multiplyScalar(.5);
  const item=mesh(p,new THREE.CylinderGeometry(r,r,start.distanceTo(end),detail(10,5)),mat,...mid.toArray(),name);
  item.quaternion.setFromUnitVectors(new THREE.Vector3(0,1,0),end.sub(start).normalize()); return item;
}
function wire(p,points,mat=M.copper,r=.013) {
  const curve=new THREE.CatmullRomCurve3(points.map(v=>new THREE.Vector3(...v)));
  const segments=detail(Math.max(12,points.length*8),Math.max(4,points.length*2));
  return mesh(p,new THREE.TubeGeometry(curve,segments,r,detail(6,4),false),mat);
}
function board(p,w=3.5,d=2.5) { box(p,w,.09,d,M.wood,0,-.67,0); box(p,w-.08,.009,d-.08,M.paper,0,-.62,0); }
function ruler(p,x,z,length=2) {
  box(p,length,.025,.12,M.paper,x,-.565,z);
  for(let i=0;i<=20;i++) box(p,.008,.004,i%5===0?.07:.04,M.black,x-length/2+i*length/20,-.548,z);
}
function pin(p,x,z,color=M.red) { rod(p,[x,-.57,z],[x,-.19,z],.012,M.steel); sphere(p,.035,color,x,-.16,z); }
function ray(p,points,mat=M.red) { wire(p,points,mat,.011); const a=points.at(-2),b=points.at(-1),v=new THREE.Vector3(...b).sub(new THREE.Vector3(...a)).normalize(); const tip=new THREE.Vector3(...b).clone().addScaledVector(v,-.08); const cone=mesh(p,new THREE.ConeGeometry(.045,.11,8),mat,...tip.toArray()); cone.quaternion.setFromUnitVectors(new THREE.Vector3(0,1,0),v); }
function slab(p,x=0) { return box(p,1.05,.34,.62,M.glass,x,-.37,0); }
function prism(p) {
  const shape=new THREE.Shape(); shape.moveTo(-.5,-.38);shape.lineTo(.5,-.38);shape.lineTo(0,.46);shape.closePath();
  const geo=new THREE.ExtrudeGeometry(shape,{depth:.52,bevelEnabled:true,bevelSize:.025,bevelThickness:.025,bevelSegments:2});
  const item=mesh(p,geo,M.glass,0,-.2,-.25); item.rotation.x=Math.PI/2; return item;
}
function clip(name,object,axis,values,times=[0,1.5,3]) {
  const vectors=values.flatMap(value=>axis==='position' ? [object.position.x+value[0],object.position.y+value[1],object.position.z+value[2]] : [value[0],value[1],value[2]]);
  return new THREE.AnimationClip(name,3,[new THREE.VectorKeyframeTrack(`${object.name}.${axis}`,times,vectors)]);
}
function markerPath(p,name,points) {
  const marker=sphere(p,.05,M.gold,...points[0]);marker.name=name;
  return new THREE.AnimationClip('Ray propagation',3,[new THREE.VectorKeyframeTrack(
    `${name}.position`,points.map((_,index)=>3*index/(points.length-1)),points.flat())]);
}
function base() { const scene=new THREE.Scene(); scene.name='Class 10 apparatus'; return scene; }

function glassSlab() {
  const s=base();board(s);slab(s);ruler(s,0,.82);[-1.15,-.77,.76,1.15].forEach((x,i)=>pin(s,x,i<2?.24:-.12));
  ray(s,[[-1.5,-.54,.23],[-.55,-.54,.20],[.47,-.54,-.08],[1.48,-.54,-.11]]);
  return [s,[markerPath(s,'RefractedPhoton',[[-1.5,-.49,.23],[-.55,-.49,.20],[.47,-.49,-.08],[1.48,-.49,-.11]])]];
}
function waterMirror() {
  const s=base();board(s,3.1,2.5);box(s,.18,1.9,.18,M.dark,-1.1,.25,0);box(s,.38,.12,.28,M.red,-1.1,.75,0);
  cylinder(s,.62,.11,M.dark,0,-.47,0);cylinder(s,.52,.025,M.water,0,-.39,0);
  rod(s,[0,-.35,0],[0,.92,0],.012,M.steel);sphere(s,.035,M.red,0,.92,0);
  box(s,.15,1.55,.05,M.paper,.85,.16,0);for(let i=0;i<9;i++)box(s,.07,.008,.012,M.black,.85,-.5+i*.16,.04);
  const needle=rod(s,[-1.05,.68,0],[-.08,.68,0],.015,M.steel,'Needle');needle.name='Needle';
  return [s,[clip('Parallax adjustment',needle,'position',[[0,0,0],[0,-.18,0],[0,0,0]])]];
}
function criticalAngle() {
  const s=base();board(s);prism(s);box(s,.34,.25,.35,M.dark,-1.25,-.44,.1);
  ray(s,[[-1.1,-.3,.1],[-.35,-.3,.08],[.05,-.3,-.27]],M.red);
  ray(s,[[.05,-.3,-.27],[.52,-.3,.12],[1.05,-.3,.12]],M.blue);
  rod(s,[.05,-.3,-.55],[.05,-.3,.52],.008,M.black);
  const arc=mesh(s,new THREE.TorusGeometry(.32,.009,6,24,Math.PI*.75),M.gold,.05,-.28,-.27);
  arc.rotation.x=Math.PI/2;
  ray(s,[[.05,-.3,-.27],[.32,-.3,-.47],[.65,-.3,-.55]],M.gold);
  return [s,[markerPath(s,'InternalPhoton',[[-.35,-.25,.08],[.05,-.25,-.27],[.52,-.25,.12],[1.05,-.25,.12]])]];
}
function prismDeviation() {
  const s=base();board(s);prism(s);[-1.23,-.82,.88,1.25].forEach((x,i)=>pin(s,x,i<2?.05:.14));
  ray(s,[[-1.5,-.3,.05],[-.35,-.3,.05],[.25,-.3,.15]],M.red);
  ray(s,[[.25,-.3,.15],[1.48,-.3,.4]],M.blue);
  return [s,[markerPath(s,'PrismPhoton',[[-1.5,-.25,.05],[-.35,-.25,.05],[.25,-.25,.15],[1.48,-.25,.4]])]];
}
function lens(p,x) {
  const glass=mesh(p,new THREE.SphereGeometry(.36,detail(24,12),detail(16,8),0,Math.PI*2,0,Math.PI),M.glass,x,.15,0);
  glass.scale.set(.26,1,1);glass.rotation.z=Math.PI/2;
  const rim=mesh(p,new THREE.TorusGeometry(.37,.04,detail(8,5),detail(32,16)),M.dark,x,.15,0);rim.rotation.y=Math.PI/2;
  rod(p,[x,-.55,0],[x,-.22,0],.035,M.steel);box(p,.3,.08,.35,M.red,x,-.54,0);
}
function opticalRail(p) { box(p,3.4,.16,.42,M.wood,0,-.65,0);ruler(p,0,.27,3.1); }
function lensParallax() {
  const s=base();opticalRail(s);lens(s,0);rod(s,[-1,-.53,0],[-1,.55,0],.015,M.steel);rod(s,[1.1,-.53,0],[1.1,.43,0],.015,M.steel);
  sphere(s,.04,M.red,-1,.55,0);sphere(s,.04,M.red,1.1,.43,0);
  ray(s,[[-1,.55,0],[0,.47,0],[1.1,.43,0]],M.red);
  return [s,[markerPath(s,'LensPhoton',[[-1,.58,0],[0,.5,0],[1.1,.46,0]])]];
}
function telescope() {
  const s=base();opticalRail(s);lens(s,-1.15);lens(s,1.05);
  [-.17,0,.17].forEach(z=>{
    ray(s,[[-1.7,.27,z],[-1.15,.27,z]],M.red);
    ray(s,[[-1.15,.27,z],[.42,.15,0],[1.05,.15,0]],M.gold);
    ray(s,[[1.05,.15,0],[1.65,.1,-z]],M.blue);
  });
  return [s,[markerPath(s,'TelescopePhoton',[[-1.7,.29,.17],[-1.15,.29,.17],[.42,.17,0],[1.05,.17,0],[1.65,.12,-.17]])]];
}
function microscope() {
  const s=base();box(s,2.5,.18,2,M.dark,0,-.65,0);box(s,.8,.08,.7,M.steel,0,-.25,0);
  rod(s,[.83,-.55,.1],[.83,1.1,.1],.08,M.dark);rod(s,[.83,1.05,.1],[.3,1.3,.1],.1,M.dark);
  rod(s,[.28,1.2,.1],[-.35,.24,.1],.12,M.dark);cylinder(s,.17,.07,M.steel,-.37,.2,.1);
  const ocular=mesh(s,new THREE.TorusGeometry(.27,.04,detail(8,5),detail(24,14)),M.dark,.25,1.26,.1);ocular.rotation.x=Math.PI/2;
  const stage=box(s,.9,.055,.73,M.dark,0,-.09,.1);
  box(s,.48,.017,.38,M.glass,0,-.05,.1);
  const objective=mesh(s,new THREE.TorusGeometry(.24,.03,detail(8,5),detail(24,14)),M.gold,-.25,.36,.1);objective.rotation.x=Math.PI/2;
  [-.3,-.15,0,.15,.3].forEach(x=>rod(s,[x,.49,.1],[x,-.02,.1],.008,M.gold));
  ray(s,[[0,-.16,.1],[-.3,.22,.1],[.28,1.25,.1]],M.blue);
  sphere(s,.18,M.steel,.95,.4,.1);
  return [s,[markerPath(s,'MicroscopePhoton',[[0,-.16,.1],[-.3,.22,.1],[.28,1.25,.1]])]];
}

function meter(p,x,z,kind='A') {
  box(p,.53,.48,.38,M.dark,x,-.37,z);box(p,.48,.34,.015,M.paper,x,-.31,z+.212);
  for(let i=0;i<7;i++){
    const theta=Math.PI*.2+i*Math.PI*.1;
    const px=x+.16*Math.cos(theta),py=-.44+.16*Math.sin(theta);
    rod(p,[px,py,z+.235],[px+.025*Math.cos(theta),py+.025*Math.sin(theta),z+.235],.004,M.black);
  }
  const pivot=new THREE.Group();pivot.name=`MeterNeedle${kind}${String(x).replace('-','m')}`;pivot.position.set(x,-.44,z+.24);p.add(pivot);
  rod(pivot,[0,0,0],[.11,.16,0],.008,M.red);sphere(p,.024,M.black,x,-.44,z+.245);
  sphere(p,.018,M.red,x-.17,-.52,z+.23);sphere(p,.018,M.black,x+.17,-.52,z+.23);
  return pivot;
}
function supply(p,x,z) {box(p,.65,.53,.5,M.dark,x,-.35,z);cylinder(p,.065,.025,M.steel,x-.19,-.34,z+.26);sphere(p,.025,M.red,x+.23,-.5,z+.27);}
function resistor(p,x,z) {
  const body=rod(p,[x-.17,-.48,z],[x+.17,-.48,z],.055,M.paper);[x-.09,x,x+.09].forEach((v,i)=>rod(p,[v,-.48,z],[v+.015,-.48,z],.057,[M.gold,M.black,M.red][i]));return body;
}
function switchPart(p,x,z) {box(p,.38,.08,.23,M.wood,x,-.55,z);rod(p,[x-.12,-.47,z],[x+.1,-.39,z],.015,M.steel);}
function rheostat(p,x,z) {
  box(p,.7,.08,.28,M.dark,x,-.53,z);rod(p,[x-.35,-.42,z],[x+.35,-.42,z],.09,M.steel);
  for(let i=0;i<17;i++)rod(p,[x-.32+i*.04,-.51,z-.07],[x-.32+i*.04,-.51,z+.07],.013,M.copper);
  box(p,.07,.15,.3,M.red,x+.22,-.35,z);
}
function circuitWires(p,paths) {paths.forEach((v,i)=>wire(p,v,i%2?M.black:M.red,.015));}
function electrical(kind) {
  const s=base();board(s,3.6,2.5);supply(s,-1.25,-.65);switchPart(s,-.25,-.75);
  meter(s,-.9,.65,'A');
  const needle=kind===11?meter(s,.15,.3,'G'):meter(s,.65,.65,'V');
  rheostat(s,1.05,-.65);
  if(kind===8) resistor(s,.12,.18);
  if(kind===9) {resistor(s,-.2,.2);resistor(s,.43,.2);}
  if(kind===10) {resistor(s,-.15,.1);resistor(s,-.15,.5);}
  if(kind===11) {box(s,.4,.13,.25,M.wood,.8,-.45,0);resistor(s,.8,-.08);}
  const at=(x,z)=>[x,-.54,z];
  const positive=at(-1.03,-.65),negative=at(-1.47,-.65);
  const feed=at(1.42,.24),returnNode=at(-.55,.24);
  const paths=[
    [positive,at(-.45,-.75)],
    [at(-.05,-.75),at(.7,-.75),at(.7,-.65)],
    [at(1.4,-.65),at(1.42,-.65),feed],
    [returnNode,at(-.73,.88)],
    [at(-1.07,.88),at(-1.48,.88),negative],
  ];
  if(kind===8){
    paths.push([feed,at(.29,.18)],[at(-.05,.18),returnNode]);
    paths.push([at(.29,.18),at(.48,.88)],[at(-.05,.18),at(.82,.88)]); // voltmeter parallel
  } else if(kind===9){
    paths.push([feed,at(.6,.2)],[at(.26,.2),at(-.03,.2)],[at(-.37,.2),returnNode]);
    paths.push([at(.6,.2),at(.48,.88)],[at(-.37,.2),at(.82,.88)]);
  } else if(kind===10){
    paths.push([feed,at(.42,.24),at(.42,.1),at(.02,.1)],[at(.42,.24),at(.42,.5),at(.02,.5)]);
    paths.push([at(-.32,.1),at(-.53,.1),returnNode],[at(-.32,.5),at(-.53,.5),returnNode]);
    paths.push([feed,at(.48,.88)],[returnNode,at(.82,.88)]);
  } else {
    paths.push([feed,at(.4,.3)],[at(-.1,.3),returnNode]);
    paths.push([at(.4,.3),at(.97,-.08)],[at(.63,-.08),returnNode]); // adjustable shunt
  }
  circuitWires(s,paths);
  const angles=kind===11?[0,-.6,-.3,0]:[0,-.35,0];
  const times=angles.map((_,index)=>3*index/(angles.length-1));
  const turns=angles.flatMap(angle=>new THREE.Quaternion().setFromAxisAngle(new THREE.Vector3(0,0,1),angle).toArray());
  const dynamic=new THREE.AnimationClip(kind===11?'Half deflection':'Meter deflection',3,[
    new THREE.QuaternionKeyframeTrack(`${needle.name}.quaternion`,times,turns)]);
  return [s,[dynamic]];
}
function magnetField() {
  const s=base();board(s,3.5,2.4);box(s,.7,.27,.45,M.blue,-.36,-.45,0);box(s,.7,.27,.45,M.red,.34,-.45,0);
  for(let side of [-1,1])for(let k=0;k<3;k++){
    const pts=[];
    for(let i=0;i<=18;i++){const t=i/18;pts.push([.7-1.4*t,-.29,side*(.15+Math.sin(t*Math.PI)*(.22+k*.16))]);}
    wire(s,pts,M.blue,.01);
  }
  const compass=cylinder(s,.16,.035,M.steel,-1.1,-.48,.75);cylinder(s,.13,.04,M.paper,-1.1,-.44,.75);
  const needle=box(s,.28,.017,.027,M.red,-1.1,-.40,.75,'CompassNeedle');
  const turns=[0,1.2,0].flatMap(angle=>new THREE.Quaternion().setFromAxisAngle(new THREE.Vector3(0,1,0),angle).toArray());
  return [s,[new THREE.AnimationClip('Compass follows field',3,[
    new THREE.QuaternionKeyframeTrack('CompassNeedle.quaternion',[0,1.5,3],turns)])]];
}
const builders=[glassSlab,waterMirror,criticalAngle,prismDeviation,lensParallax,telescope,microscope,
  ()=>electrical(8),()=>electrical(9),()=>electrical(10),()=>electrical(11),magnetField];
if (!mobileOnly) await mkdir(output,{recursive:true});
const exporter=new GLTFExporter();
const mobileEntries=[];
for(const target of mobileOnly ? ['mobile'] : ['web','mobile']){
  mobile=target==='mobile';
  for(let i=0;i<builders.length;i++){
    const [scene,animations]=builders[i]();
    const binary=Buffer.from(await exporter.parseAsync(scene,{binary:true,animations,trs:true,onlyVisible:true}));
    const name=`experiment-${String(i+1).padStart(2,'0')}.glb`;
    if(mobile) mobileEntries.push(`  ${101+i}: '${binary.toString('base64')}',`);
    else await writeFile(path.join(output,name),binary);
    console.log(`${target} ${name}: ${binary.length} bytes, ${animations.length} animation`);
  }
}
await writeFile(new URL('../src/data/class10ModelBytes.native.js',import.meta.url),
  `// Generated by scripts/build-class10-models.mjs --mobile-only.\nexport const class10ModelBytes = {\n${mobileEntries.join('\n')}\n};\n`);
