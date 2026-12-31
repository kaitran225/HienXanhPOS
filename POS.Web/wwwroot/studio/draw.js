// Design coordinates stay at 1080 wide regardless of output resolution.
const palettes=[
 ['Tea garden','#faf2d9','#294d30','#a9bd74','#638449','#304f32','#c65a31','green'],
 ['Espresso','#43291f','#ffecd0','#c79463','#895339','#5e3526','#a53f20','gold'],
 ['Citrus','#fff1d4','#76361a','#f4bc58','#e58539','#ae5025','#375830','brown'],
 ['Forest','#183f34','#fff3d1','#75965b','#436743','#18362b','#be5025','white'],
 ['Blush','#ffe1d7','#642c2c','#e8a58e','#bf6859','#783e39','#853f2a','brown']
]
const layouts=['Garden','Halo','Split','Bold','Duo','Echo','White','Macro','Sage','Noir','Tile','Amber','Pine','Ivory','Mirror','Pair']
const canvas=document.getElementById('poster')
let ctx=canvas.getContext('2d')
function exportWidth(format){return Math.round(4096*1080/format)}
function render4K(s,assets){
 const target=document.createElement('canvas')
 const preview=ctx
 try{
  ctx=target.getContext('2d')
  draw(s,...assets,4096)
  return target
 }finally{
  ctx=preview
 }
}
let photoBox
function ellipse(x,y,w,h,color){
 ctx.fillStyle=color;ctx.beginPath();ctx.ellipse(x,y,w,h,0,0,Math.PI*2);ctx.fill()
}
function sprig(x,y,size,angle,color){
 ctx.save();ctx.translate(x,y);ctx.rotate(angle);ctx.scale(size,size)
 ctx.lineWidth=3;ctx.strokeStyle=color;ctx.fillStyle=color
 ctx.stroke(new Path2D('M0 0 Q-40 -140 0 -370'))
 for(let j=0;j<7;j++){
  ctx.save();ctx.translate(-17*Math.sin(j*.51),-45-j*47)
  ctx.rotate((j%2?1:-1)*(1.32-j*.13))
  ctx.scale(1-j*.055,1-j*.055)
  ctx.fill(new Path2D('M0 0 Q-72 -67 0 -185 Q58 -88 0 0 M0 -5 Q-12 -66 0 -150 Q-6 -72 0 -5'),'evenodd')
  ctx.restore()
 }
 ctx.restore()
}
function garden(h,a,b,c){
 for(const [k,color] of [a,b,c].entries()){
  ctx.save()
  if(k===1){ctx.translate(1080,0);ctx.scale(-1,1)}
  ctx.translate(0,h*(.51+k*.135))
  const hill=new Path2D('M-5 0 C350 -42 510 288 1090 205 V2000 H-5 Z')
  ctx.fillStyle=color;ctx.fill(hill);ctx.clip(hill)
  ctx.strokeStyle='#fff5ce40';ctx.lineWidth=2
  for(let i=0;i<46;i++){
   ctx.beginPath();ctx.moveTo(-20,i*15)
   ctx.bezierCurveTo(310,i*4-32,550,310+i*11,1110,213+i*24);ctx.stroke()
  }
  ctx.restore()
 }
 sprig(42,h+66,1.05,.51,c);sprig(1075,h+23,1.24,-.46,c)
 sprig(65,h+110,.86,.85,a);sprig(980,h+165,.98,-.72,a)
}
function type(str,x,y,max,font,color,align='center'){
 ctx.fillStyle=color;ctx.textAlign=align;ctx.textBaseline='middle';ctx.font=font
 ctx.fillText(str,x,y,max)
}
function draw(s,img,logo,second,outputHeight=+s.format){
 const h=+s.format
 ctx.canvas.height=outputHeight
 ctx.canvas.width=Math.round(1080*outputHeight/h)
 ctx.scale(ctx.canvas.width/1080,outputHeight/h)
 if(s.layout>=7)return scenePoster(s,img,logo,second,h)
 if(s.layout===5)return echoPoster(s,img,logo,h)
 if(s.layout===6)return whitePoster(s,img,h)
 if(s.layout===3)return boldPoster(s,img,logo,h)
 if(s.layout===4)return duoPoster(s,img,second,logo,h)
 classic(s,img,logo,h)
}
// Fit by visible bounds, keeping Vietnamese accents inside the allocated space.
function lettering(str,x,y,w,h,color,face='600 @px "Segoe UI",Arial',tracking=0,align='center'){
 if(!str.trim())return
 ctx.save()
 ctx.font=face.replace('@','160')
 ctx.letterSpacing=tracking+'px'
 ctx.textBaseline='alphabetic';ctx.textAlign=align
 const m=ctx.measureText(str)
 const factor=Math.min(w/Math.max(1,m.width),h/Math.max(1,m.actualBoundingBoxAscent+m.actualBoundingBoxDescent))
 ctx.translate(x,y);ctx.scale(factor,factor)
 ctx.fillStyle=color;ctx.fillText(str,0,(m.actualBoundingBoxAscent-m.actualBoundingBoxDescent)/2)
 ctx.restore()
}
const roman='@px Georgia,serif',ital='italic @px Georgia,serif',block='900 @px "Segoe UI",Arial'
function fine(str,x,y,w,ink,align='center',height=32){
 lettering(str.toUpperCase(),x,y,w,height,ink,'600 @px "Segoe UI",Arial',12,align)
}
function rule(x,y,w,ink){
 ctx.fillStyle=ink;ctx.fillRect(x,y,w,2)
}
function classic(s,img,logo,h){
 const [,paper,ink,a,b,c]=palettes[s.theme]
 const split=s.layout===2,halo=s.layout===1
 ctx.fillStyle=paper;ctx.fillRect(0,0,1080,h)
 if(split){
  ctx.fillStyle=ramp(0,h*.5,0,h,b,c);ctx.fillRect(0,h*.5,1080,h*.5)
  mark(logo,167,h*.074,208)
  fine(s.price,1014,h*.074,350,ink,'right',34)
  rule(65,h*.134,950,ink)
  lettering(s.headline.toUpperCase(),540,h*.225,958,h*.123,ink,block,-5)
  fine(s.tagline,540,h*.343,845,ink)
  for(const x of [103,977])sparkle(x,h*.575,32,paper)
 }else{
  const r=Math.min(435,h*.29)
  ellipse(540,h*.632,r,r,ramp(0,h*.34,0,h*.9,a,paper))
  if(halo){
   ctx.strokeStyle=ink;ctx.lineWidth=2
   ctx.strokeRect(33,33,1014,h-66)
   ctx.beginPath();ctx.arc(540,h*.632,r+16,0,Math.PI*2);ctx.stroke()
   sprig(92,h-45,.76,.51,b);sprig(988,h-45,.76,-.51,b)
  }else garden(h,a,b,c)
  mark(logo,540,h*.086,214)
  lettering(s.headline,540,h*.214,926,h*.104,ink,halo?roman:ital,-4)
  fine(s.tagline,540,h*.309,860,ink)
  if(s.price){
   ctx.fillStyle=ink;ctx.beginPath();ctx.roundRect(423,h*.38-29,234,58,29);ctx.fill()
   fine(s.price,540,h*.38,198,paper,'center',28)
  }
 }
 product(s,img,540,h*(split?.926:.916),Math.min(h*(split?.535:.484),890))
}
