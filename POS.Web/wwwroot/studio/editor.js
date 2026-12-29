const $=id=>document.getElementById(id)
const fields=['headline','tagline','price','logo','scale','format']
const drinks=i=>({drink:i,headline:menu[i][3]||menu[i][0],price:menu[i][1]+'.000 ₫',tagline:menu[i][2],scale:100,x:0,y:0})
const defaults={menuVersion:2,shadow:true,repeatText:"",...drinks(0),theme:0,layout:4,second:drinks(5),side:0,campaign:'New Drink',format:'1350',logo:'auto',adjustments:{}}
let state={...defaults}, zoom=1, timer, version=0, drag, lastEdit=''
const back=[],forward=[],images=new Map()
let assets,exportURL
try{
 const saved=JSON.parse(localStorage.hienXanhPoster||'{}')
 if(!saved.menuVersion){
  // The old menu included a removed drink at index 9.
  for(const slot of [saved,saved.second]){
   if(slot?.drink===9)Object.assign(slot,drinks(slot===saved?0:5))
   else if(slot?.drink>9)slot.drink--
  }
  if(saved.adjustments)delete saved.adjustments['Nước dừa']
 }
 state={...defaults,...saved}
}catch{}
$('brand').src=sources.dark
$('count').textContent=menu.length
function notify(msg){
 clearTimeout(timer);$('notice').textContent=msg
 timer=setTimeout(()=>$('notice').textContent='',3500)
}
function picture(key){
 if(!images.has(key)){
  const img=new Image()
  img.src=sources[key]
  images.set(key,img.decode().then(()=>img))
 }
 return images.get(key)
}
function resize(){
 const area=$('stage'), css=getComputedStyle(area)
 const width=Math.min(area.clientWidth-2*parseFloat(css.paddingLeft)-2,
  (area.clientHeight-2*parseFloat(css.paddingTop)-2)*1080/state.format)
 canvas.style.width=width*zoom+'px'
 canvas.style.height=width*zoom*state.format/1080+'px'
 $('fit').textContent=zoom===1?'Fit':Math.round(zoom*100)+'%'
}
new ResizeObserver(resize).observe($('stage'))
function zoomTo(v){zoom=Math.max(.5,Math.min(3,v));resize()}
$('minus').onclick=()=>zoomTo(zoom-.25)
$('plus').onclick=()=>zoomTo(zoom+.25)
$('fit').onclick=()=>zoomTo(1)
function choice(parent,name,action){
 const btn=document.createElement('button')
 btn.title=name;btn.setAttribute('aria-label',name);btn.onclick=action
 $(parent).append(btn);return btn
}
function active(id,n){
 Array.from($(id).children).forEach((b,i)=>{
  b.classList.toggle('active',i===n);b.setAttribute('aria-pressed',i===n)
 })
}
const rightSide=()=>paired(state.layout)&&state.side===1
const current=()=>rightSide()?{...state.second,adjustments:state.adjustments}:state
function editPhoto(patch,group){
 change(rightSide()?{second:{...state.second,...patch}}:patch,group)
}
Array.from($('slots').children).forEach((b,side)=>b.onclick=()=>change({side}))
$('campaign').oninput=()=>change({campaign:$('campaign').value},'campaign')
$('campaign').onchange=()=>{lastEdit=''}
// Only render visible library tiles. Keep their small canvases out of the poster cache.
const visibleTiles=new Set()
async function updateTile(tile){
 const s={drink:Number(tile.dataset.index),adjustments:state.adjustments}
 const key=JSON.stringify(settings(s))
 if(tile.dataset.grade===key)return
 tile.dataset.grade=key
 try{
  const img=await drinkPhoto(s)
  if(tile.dataset.grade!==key)return
  const g=tile.getContext('2d')
  g.imageSmoothingQuality='high'
  g.globalCompositeOperation='copy'
  g.drawImage(adjustedPhoto(s,img,tile.width,null),0,0,tile.width,tile.height)
 }catch(error){
  delete tile.dataset.grade
  console.error(error)
 }
}
const tileObserver=new IntersectionObserver(entries=>{
 for(const {target,isIntersecting} of entries){
  if(isIntersecting){visibleTiles.add(target);updateTile(target)}
  else visibleTiles.delete(target)
 }
})
menu.forEach(([name,,,short],i)=>{
 const btn=choice('drinks',name,()=>editPhoto(drinks(i)))
 const frame=document.createElement('div'),tile=document.createElement('canvas')
 tile.width=tile.height=320
 tile.dataset.index=i
 frame.append(tile);btn.append(frame,short||name)
 tileObserver.observe(tile)
})
;['All','Coffee','Cacao','Matcha','Other'].forEach((name,i)=>{
 choice('filters',name,()=>{
  active('filters',i)
  Array.from($('drinks').children).forEach((b,j)=>{
   b.hidden=i!==0&&i!==([1,3,4,5].includes(j)?1:[6,7].includes(j)?2:menu[j][0].startsWith('Matcha')?3:4)
  })
 }).textContent=name
})
active('filters',0)
$('shadow').onchange=()=>change({shadow:$('shadow').checked})
$('repeatText').oninput=()=>change({repeatText:$('repeatText').value},'repeatText')
$('repeatText').onchange=()=>{lastEdit=''}
layouts.forEach((name,i)=>{
 const btn=choice('layouts',name,()=>change({layout:i,x:0,y:0,side:0,...(paired(i)&&state.second.drink===state.drink?{second:drinks(state.drink===5?0:5)}:{})}))
 const art=['<path fill="#80965c" d="M0 26Q8 19 20 29T36 24V44H0Z"/>','<circle cx="18" cy="26" r="14" fill="#aabc8d"/>','<path fill="#819660" d="M0 20H36V44H0Z"/>'][i]
 const echo='<path d="M4 7H32M4 13H32M4 19H32M4 25H32" stroke="#879161" stroke-width="4"/><path fill="#344825" d="M10 18H26L23 39H13Z"/>'
 const white='<rect width="36" height="44" fill="white"/><ellipse cx="14" cy="36" rx="13" ry="2" fill="#ccc"/><path fill="#b2794a" d="M10 13H26L23 36H13Z"/><path fill="#ebd9bd" d="M12 27H24L23 36H13Z"/>'
 const bold='<circle cx="18" cy="25" r="11" fill="#ed5018"/><path d="M3 5H17 M3 10H25" stroke="#371c10" stroke-width="4"/><path fill="#482612" d="M11 20H25L23 38H13Z"/>'
 const duo='<path fill="#679338" d="M0 31L36 17V44H0Z"/><path d="M5 6H31" stroke="#477125" stroke-width="5"/><path fill="#294d30" d="M4 19H17L15 37H6Z"/><path fill="#66351e" d="M19 12H32L30 29H21Z"/>'
 if(i>=7){btn.innerHTML=sceneIcon(i)+name;return}
 btn.innerHTML='<svg viewBox="0 0 36 44"><rect width="36" height="44" rx="2" fill="#f7edcf"/>'+(i===3?bold:i===4?duo:i===5?echo:i===6?white:art+'<path d="M7 7H29M12 11H24" stroke="#4d603b" stroke-width="2"/><path fill="#3e5135" d="M12 18H24L22 37H14Z"/>')+'</svg>'+name
})
palettes.forEach(([name,paper,ink,a,b],i)=>{
 choice('colors',name,()=>change({theme:i})).style.background='linear-gradient(125deg,'+paper+' 48%,'+b+' 49% 74%,'+ink+' 75%)'
})
function adjust(patch,group){
 const name=menu[current().drink][0]
 change({adjustments:{...state.adjustments,[name]:{...settings(current()),...patch}}},group)
}
for(const [i,key] of sliders.entries()){
 const control=document.createElement('div')
 const label=['Sharpness','Vibrance','Contrast','Layer separation','Brightness'][i]
 control.innerHTML='<label for="'+key+'">'+label+'<output id="'+key+'Value"></output></label><input type="range" min="0" max="100" id="'+key+'">'
 $('sliders').append(control)
 $(key).oninput=()=>adjust({[key]:+$(key).value},key)
 $(key).onchange=()=>{lastEdit=''}
}
$('original').onclick=()=>adjust({enabled:false})
$('enhanced').onclick=()=>adjust({enabled:true})
$('restore').onclick=()=>adjust({...preset(menu[current().drink][0]),enabled:true})
function syncAdjustment(){
 const opt=settings(current())
 $('original').textContent=sources['original:'+menu[current().drink][0]]?'Original':'Unadjusted'
 active('compare',+opt.enabled)
 $('sliders').classList.toggle('dim',!opt.enabled)
 for(const key of sliders){
  $(key).value=opt[key]
  $(key).disabled=!opt.enabled
  $(key+'Value').value=opt[key]
 }
}
function drinkPhoto(s){
 const name=menu[s.drink][0]
 return picture(settings(s).enabled||!sources['original:'+name]?name:'original:'+name)
}
async function refresh(){
 syncAdjustment()
 visibleTiles.forEach(updateTile)
 const v=++version
 $('export').disabled=true
 $('undo').disabled=!back.length;$('redo').disabled=!forward.length
 const ui={...state,...current()}
 $('echoTools').hidden=state.layout!==5
 $('whiteTools').hidden=state.layout<6||state.layout===7
 $('paletteTools').hidden=state.layout>=6
 $('textTools').hidden=state.layout===6
 $('shadow').checked=state.shadow
 $('repeatText').placeholder=echoTitle(state.drink)
 $('duoTools').hidden=!paired(state.layout)
 $('taglineRow').hidden=paired(state.layout)
 active('slots',state.side)
 active('layouts',state.layout);active('colors',state.theme);active('drinks',ui.drink)
 for(const k of [...fields,'campaign','repeatText'])if($(k).value!==String(ui[k]))$(k).value=ui[k]
 $('pixels').textContent=exportWidth(state.format)+' × 4096 px'
 $('percent').value=ui.scale+'%'
 try{localStorage.hienXanhPoster=JSON.stringify(state)}catch{}
 const auto=state.layout>=7?([7,13].includes(state.layout)?'green':'white'):paired(state.layout)?'white':state.layout===3&&!state.theme?'brown':palettes[state.theme][7]
 const key=state.logo==='auto'?auto:state.logo
 try{
  const [img,logo,second]=await Promise.all([drinkPhoto(state),key==='off'?null:picture(key),paired(state.layout)?drinkPhoto({...state.second,adjustments:state.adjustments}):hasSet(state.layout)?picture('sets'):null])
  if(v!==version)return
  assets=[img,logo,second]
  draw(state,...assets);resize();$('export').disabled=false
 }catch(err){console.error(err);notify('Unable to load the image. Reset the poster to retry.')}
}
function change(patch,group=''){
 if(!group||group!==lastEdit)back.push(state)
 if(back.length>100)back.shift()
 lastEdit=group;forward.length=0;state={...state,...patch};refresh()
}
for(const k of fields){
 $(k).oninput=()=>['logo','format'].includes(k)?change({[k]:$(k).value},k):editPhoto({[k]:k==='scale'?+$(k).value:$(k).value},k)
 $(k).onchange=()=>{lastEdit=''}
}
function historyStep(from,to){
 if(!from.length)return
 lastEdit='';to.push(state);state=from.pop();refresh()
}
$('undo').onclick=()=>historyStep(back,forward)
$('redo').onclick=()=>historyStep(forward,back)
$('reset').onclick=()=>change(defaults)
$('center').onclick=()=>editPhoto({x:0,y:0})
document.addEventListener('keydown',e=>{
 if(e.target.tagName==='INPUT')return
 if((e.ctrlKey||e.metaKey)&&['z','y'].includes(e.key.toLowerCase())){
  e.preventDefault();$(e.shiftKey||e.key==='y'?'redo':'undo').click()
 }
})
canvas.onpointerdown=e=>{
 if(!photoBox||e.button!==0)return
 const r=canvas.getBoundingClientRect()
 const {left,top,size}=photoBox
 const px=(e.clientX-r.left)*1080/r.width,py=(e.clientY-r.top)*state.format/r.height
 if(paired(state.layout)){
  const side=pairBoxes.findIndex(box=>Math.abs(px-box.left-box.size/2)<.255*box.size&&Math.abs(py-box.top-box.size/2)<.38*box.size)
  if(side<0)return
  if(side!==state.side)change({side})
 }else if(px<left||py<top||px>left+size||py>top+size)return
 drag={x:e.clientX,y:e.clientY,r,start:current()}
 canvas.setPointerCapture(e.pointerId)
}
canvas.onpointermove=e=>{
 if(!drag)return
 const clamp=n=>Math.max(-.45,Math.min(.45,n))
 editPhoto({x:clamp(drag.start.x+(e.clientX-drag.x)/drag.r.width),
 y:clamp(drag.start.y+(e.clientY-drag.y)/drag.r.height)},'drag')
}
canvas.onlostpointercapture=()=>{drag=null;lastEdit=''}
$('save').onclose=()=>{URL.revokeObjectURL(exportURL)}
$('export').onclick=async()=>{
 const name=((paired(state.layout)?state.campaign:state.headline)||'Hiên Xanh').replace(/[\\/:*?"<>|]/g,'-')+' - '+exportWidth(state.format)+'x4096.png'
 const button=$('export'),v=version
 button.disabled=true
 try{
 const target=render4K(state,assets)
 const blob=await new Promise(resolve=>target.toBlob(resolve,'image/png'))
 target.width=0
 if(v!==version)return
 if(!blob)throw Error('Could not encode PNG')
 exportURL=URL.createObjectURL(blob)
 $('download').href=$('result').src=exportURL
 $('download').download=$('filename').textContent=name
 $('saveAs').hidden=!window.showSaveFilePicker
 $('save').showModal()
 }catch(error){console.error(error);notify('4K export failed. Try closing other tabs and retrying.')}
 finally{if(v===version)button.disabled=false}
}
$('saveAs').onclick=async()=>{
 try{
  const handle=await window.showSaveFilePicker({suggestedName:$('download').download,types:[{description:'PNG',accept:{'image/png':['.png']}}]})
  const data=await (await fetch($('result').src)).blob()
  const file=await handle.createWritable()
  await file.write(data)
  await file.close()
  $('save').close()
  notify('Poster saved')
 }catch(error){
  if(error.name!=='AbortError')$('filename').textContent='Could not save. Try Download PNG or save the image directly.'
 }
}
refresh()

