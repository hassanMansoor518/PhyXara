const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const assert = require('node:assert/strict');
const { createRequire } = require('node:module');
// Focused regression checks with mocked native hosts; this does not render an Android UI.
const root = process.argv[2] || path.resolve(path.dirname(process.argv[1]), '..');
const req = createRequire(path.join(root, 'package.json'));
const babel = req('@babel/core');
const React = req('react');
const native = { View: 'View', Text: 'Text', Pressable: 'Pressable', ActivityIndicator: 'ActivityIndicator', Image: 'Image', StyleSheet: { create: x => x } };
function load(relative, mocks = {}, globals = {}) {
 const file = path.join(root, relative);
 const code = babel.transformSync(fs.readFileSync(file, 'utf8'), { filename: file, babelrc: false, configFile: false,
 plugins: [[req.resolve('@babel/plugin-transform-typescript'), { isTSX: true }], req.resolve('@babel/plugin-transform-react-jsx'), req.resolve('@babel/plugin-transform-modules-commonjs')] }).code;
 const module = { exports: {} };
 const localRequire = id => {
   if (id in mocks) return mocks[id];
   if (id === 'react') return React;
   if (id === 'react-native') return native;
   if (id === '../theme/colors') return load('src/theme/colors.ts');
   throw new Error('Unmocked import: '+id);
 };
 vm.runInNewContext('(function(require,module,exports){'+code+'\n})', { console, setTimeout, clearTimeout, setInterval, clearInterval, ...globals }, {filename:file})(localRequire,module,module.exports);
 return module.exports;
}
let passed = 0;
function check(name, fn) { return Promise.resolve().then(fn).then(()=>{passed++; console.log('PASS '+name);}); }
function all(node) { if (!node || typeof node !== 'object') return []; return [node,...React.Children.toArray(node.props?.children).flatMap(all)]; }
(async()=>{
 const {PrimaryButton} = load('src/components/PrimaryButton.tsx');
 for (const [variant,color] of Object.entries({primary:'#FFFFFF',secondary:'#2563EB',outline:'#0F172A',danger:'#DC2626'})) {
  await check('button '+variant+' states, label, icon and loading contrast',()=>{
   const icon=React.createElement('Icon',{color:'#BADBAD'});
   const normal=PrimaryButton({title:'Action',variant,icon,onPress:()=>{}});
   assert.equal(normal.props.style({pressed:false}).opacity,1);
   assert.equal(normal.props.style({pressed:true}).opacity,.85);
   assert.equal(all(normal).find(x=>x.type==='Icon').props.color,color);
   for (const flags of [{disabled:true},{isLoading:true}]) {
    const tree=PrimaryButton({title:'Action',variant,onPress:()=>{},...flags});
    assert.equal(tree.props.disabled,true); assert.equal(tree.props.accessibilityState.disabled,true);
    assert.equal(tree.props.accessibilityLabel,'Action');
    assert.equal(tree.props.style({pressed:true}).opacity,.5);
    if(flags.isLoading) assert.equal(all(tree).find(x=>x.type==='ActivityIndicator').props.color,color);
   }
  });
 }
 await check('Tailwind emits pressed opacity and detection badge dimensions',async()=>{
  const config=req('./tailwind.config.js');
  const result=await req('postcss')([req('tailwindcss')({...config,content:[{raw:'active:opacity-85 w-[88px] h-[88px] min-h-10 min-h-12 min-h-14 bg-primary text-primary bg-primary-subtle'}]})]).process('@tailwind utilities;', {from:undefined});
  assert.match(result.css,/opacity: 0.85/); assert.match(result.css,/width: 88px/); assert.match(result.css,/height: 88px/);
  for(const h of ['2.5rem','3rem','3.5rem']) assert.ok(result.css.includes('min-height: '+h));
  assert.ok(result.css.includes('37 99 235'));
 });
 for(const [name,cx] of [['ElectricMotorFrontSvg',105],['ElectricMotorSideSvg',170]]) {
  await check(name+' reads rotation only in worklet and preserves pivot',()=>{
   let updater,adapter,angle=0,rendering=true;
   const svg=new Proxy({__esModule:true,default:'Svg'}, {get:(o,k)=>o[k]??String(k)});
   const animated={__esModule:true,default:{createAnimatedComponent:x=>x},useAnimatedProps:(fn,_,adapt)=>{updater=fn;adapter=adapt;return {};}};
   const comp=load('src/components/illustrations/'+name+'.tsx',{'react-native-svg':svg,'react-native-reanimated':animated})[name];
   comp({animatedRotation:{get:()=>{assert.equal(rendering,false);return angle;}}});
   rendering=false;
   for(angle of [0,45,90,180,360]) {
    const props=updater(); adapter(props); const [a,b,c,d,tx,ty]=props.matrix;
    assert.ok(Math.abs(a*cx+c*135+tx-cx)<1e-8);
    assert.ok(Math.abs(b*cx+d*135+ty-135)<1e-8);
    assert.equal('transform' in props,false);
   }
  });
 }
 for(const scenario of ['success','failure','unmount-success','unmount-failure','strict-replay']) {
  await check('detection lifecycle '+scenario,async()=>{
   const effects=[],updates=[],timers=new Set(),requests=[];
   const hooks={...React,useState:initial=>[initial,value=>updates.push(value)],useRef:value=>({current:value}),useCallback:fn=>fn,useEffect:fn=>effects.push(fn)};
   const service={scanDiagram:()=>new Promise((resolve,reject)=>requests.push({resolve,reject}))};
   const mocks={'react':hooks,'expo-router':{router:{},useLocalSearchParams:()=>({scanId:'s',imageUri:'photo'})},'react-native-safe-area-context':{SafeAreaView:'SafeAreaView'},'../components/AppHeader':{AppHeader:'AppHeader'},'../components/DetectionLoader':{DetectionLoader:'DetectionLoader'},'../services/scannerService':{scannerService:service},'../services/learningService':{useLearningAccount:()=>({record:()=>Promise.resolve()})}};
   const globals={setInterval:fn=>{timers.add(fn);return fn;},clearInterval:id=>timers.delete(id)};
   const screen=load('src/screens/DetectionScreen.tsx',mocks,globals).DetectionScreen();
   screen.type(screen.props); let cleanup=effects[0](); assert.equal(timers.size,1);
   if(scenario.startsWith('unmount')||scenario==='strict-replay') {cleanup();assert.equal(timers.size,0);}
   if(scenario==='strict-replay') cleanup=effects[0]();
   if(scenario.includes('failure')) requests[0].reject(new Error('offline')); else requests[0].resolve({success:true,data:{diagramId:'test'}});
   await new Promise(resolve=>setImmediate(resolve));
   if(scenario.startsWith('unmount')||scenario==='strict-replay') assert.equal(updates.length,0);
   else assert.ok(updates.length>0);
   if(scenario==='strict-replay') {assert.equal(timers.size,1);requests[1].resolve({success:true,data:{diagramId:'test'}});await new Promise(resolve=>setImmediate(resolve));assert.equal(updates.length,3);}
   assert.equal(timers.size,0);cleanup();
  });
 }
 for(const outcome of ['success','failure']) {
  await check('AI tutor prevents duplicate sends and ignores late '+outcome,async()=>{
   const effects=[],updates=[],requests=[];
   const hooks={...React,useState:initial=>[initial,value=>updates.push(value)],useRef:value=>({current:value}),useEffect:fn=>effects.push(fn)};
   const icons=new Proxy({}, {get:(_,key)=>String(key)});
   const mocks={'react':hooks,'lucide-react-native':icons,'react-native':{...native,ScrollView:'ScrollView',TextInput:'TextInput',KeyboardAvoidingView:'KeyboardAvoidingView',Platform:{OS:'android'}},'react-native-safe-area-context':{SafeAreaView:'SafeAreaView'},'../components/AppHeader':{AppHeader:'AppHeader'},'../components/ChatBubble':{ChatBubble:'ChatBubble'},'../services/aiService':{aiService:{askTutor:()=>new Promise((resolve,reject)=>requests.push({resolve,reject}))}}};
   const tree=load('src/screens/AITutorScreen.tsx',mocks).AITutorScreen();
   const cleanup=effects[0]();
   const suggestion=all(tree).find(x=>x.type==='Pressable'&&x.props.accessibilityState);
   assert.ok(suggestion);
   suggestion.props.onPress(); suggestion.props.onPress(); assert.equal(requests.length,1);
   const beforeUnmount=updates.length; cleanup();
   if(outcome==='success') requests[0].resolve({id:'test-response',text:'test'}); else requests[0].reject(new Error('offline'));
   await new Promise(resolve=>setImmediate(resolve));
   assert.equal(updates.length,beforeUnmount);
  });
 }
 console.log(passed+' focused checks passed. Native UI rendering was not exercised.');
})().catch(error=>{console.error(error);process.exitCode=1;});
