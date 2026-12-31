// Canvas layouts share the selected original or selectively retouched photo.
let pairBoxes=[]
function mark(img,x,y,w){
 if(!img)return
 const symbol=img.width/img.height<1.5
 if(symbol)w*=.48
 const h=w*img.height/img.width
 ctx.save()
 if(symbol){ctx.beginPath();ctx.arc(x,y,w/2,0,Math.PI*2);ctx.clip()}
 ctx.drawImage(img,x-w/2,y-h/2,w,h)
 ctx.restore()
}
// Footprints in the original transparent square, independent of poster scale.
function whiteShadow(name,left,top,size,surfaceOffset=-.36){
 function contact(x,y,r){
  ctx.save()
  ctx.translate(left+x*size,top+y*size)
  ctx.scale(size*r,size*r)
  function falloff(width,depth,opacity,core){
   ctx.save()
   ctx.translate(0,surfaceOffset)
   ctx.scale(width,depth)
   const gradient=ctx.createRadialGradient(0,0,0,0,0,1)
   for(const [t,weight] of [[0,1],[core,.88],[core+(1-core)*.5,.29],[1,0]]){
    gradient.addColorStop(t,'rgba(45,36,25,'+opacity*weight+')')
   }
   ellipse(0,0,1,1,gradient)
   ctx.restore()
  }
  falloff(1.65,.66,.16,.36)
  falloff(1.24,.49,.26,.65)
  falloff(1.04,.39,.54,.86)
  ctx.restore()
 }
 if(name==='Nước cam'){
  contact(.5,.783,.12)
  contact(.378,.912,.105)
 }else{
  const wide=['Bạc xỉu','Cà phê đen đá','Cà phê sữa đá'].includes(name)
  contact(.5,.783,wide?.12:.108)
 }
}
function product(s,img,x,base,height,slot=0){
 const name=menu[s.drink][0]
 const orange=name==='Nước cam'
 const size=Math.round(height*s.scale/100/(orange?.76:.625))
 x+=s.x*1080
 base+=s.y*s.format
 const left=Math.round(x-size*(orange?.466:.5))
 const top=Math.round(base-size*(orange?.914:.7833))
 const box={left,top,size}
 pairBoxes[slot]=box
 if(!slot)photoBox=box
 if(s.layout>=8)return lightProduct(s,adjustedPhoto(s,img,size,slot),box,name)
 if(s.layout<=4||s.layout===6){
  if(s.layout!==6||s.shadow)whiteShadow(name,left,top,size)
 }else if(s.layout===5){
   const ground=(cx,cy,w,h,opacity)=>{
    ctx.save()
    ctx.translate(cx,cy);ctx.scale(w,h)
    const shade=ctx.createRadialGradient(0,0,0,0,0,1)
    shade.addColorStop(0,'rgba(22,18,14,'+opacity+')')
    shade.addColorStop(1,'rgba(22,18,14,0)')
    ellipse(0,0,1,1,shade);ctx.restore()
   }
   const foot=x-(orange?.068:0)*size
   ground(foot,base-size*.006,size*.193,size*.041,.52)
   ground(foot,base-size*.002,size*.126,size*.012,.55)
 }else{
 ctx.save()
 ctx.translate(x+size*.075,base-size*.022)
 ctx.rotate(-.09)
 ctx.scale(1,.135)
 const shadow=ctx.createRadialGradient(0,0,0,0,0,size*.27)
 shadow.addColorStop(0,'#28120ac4')
 shadow.addColorStop(.4,'#361a0b70')
 shadow.addColorStop(1,'#31180500')
 ellipse(0,0,size*.27,size*.27,shadow)
 ctx.restore()
 }
 ctx.imageSmoothingQuality='high'
 ctx.drawImage(adjustedPhoto(s,img,size,slot),left,top,size,size)
}
function boldPoster(s,img,logo,h){
 const [,paper,ink,,,,accent]=palettes[s.theme]
 const bg=s.theme?paper:'#f7eadc',fg=s.theme?ink:'#351d14',pop=s.theme?accent:'#ec4c16'
 ctx.fillStyle=bg;ctx.fillRect(0,0,1080,h)
 const words=s.headline.trim().toUpperCase().split(/\s+/)
 const cut=Math.ceil(words.length/2)
 const lines=[words.slice(0,cut).join(' '),words.slice(cut).join(' ')].filter(Boolean)
 const cap=h*.115
 lines.forEach((line,j)=>lettering(line,60,h*(lines.length===1?.171:.106+j*.133),j?960:688,cap,fg,block,-6,'left'))
 fine(s.price,1015,h*.087,220,fg,'right',32)
 ellipse(1003,h*.146,11,11,pop)
 const r=Math.min(376,h*.215)
 ellipse(540,h*.538,r,r,pop)
 product(s,img,540,h*.862,Math.min(h*.505,924))
 rule(60,h*.89,960,fg)
 fine(s.tagline,60,h*.943,700,fg,'left')
 mark(logo,916,h*.943,202)
}
function sparkle(x,y,r,color){
 ctx.save();ctx.translate(x,y);ctx.fillStyle=color
 ctx.beginPath();ctx.moveTo(0,-r)
 for(let i=0;i<4;i++){ctx.quadraticCurveTo(0,0,r,0);ctx.rotate(Math.PI/2)}
 ctx.fill();ctx.restore()
}
function duoPoster(s,img,second,logo,h){
 const [,paper,ink,a,b,c]=palettes[s.theme]
 const bg=s.theme?paper:'#faf6d5',fg=s.theme?ink:'#407e25'
 const green=s.theme?b:'#85aa42',deep=s.theme?c:'#2b4d23'
 ctx.fillStyle=bg;ctx.fillRect(0,0,1080,h)
 const slope=.39*h/1080
 ctx.save();ctx.translate(540,h*.617);ctx.rotate(-Math.atan(slope))
 const blend=ctx.createLinearGradient(0,0,150,h*.47)
 blend.addColorStop(0,green);blend.addColorStop(1,deep)
 ctx.fillStyle=blend;ctx.fillRect(-1200,0,2400,h)
 ctx.textAlign='center';ctx.textBaseline='bottom'
 ctx.font='900 '+Math.round(h*.086)+'px "Segoe UI",Arial'
 ctx.fillStyle=fg
 const repeat=((s.campaign||'Hiên Xanh').toUpperCase()+'   ').repeat(10)
 ctx.globalAlpha=.36;ctx.fillText(repeat,0,-4)
 ctx.restore()
 lettering(s.campaign,540,h*.136,798,h*.125,fg,block,-5)
 sparkle(77,h*.135,34,fg);sparkle(1003,h*.135,34,fg)
 const right={layout:s.layout,...s.second,adjustments:s.adjustments,format:s.format}
 const tall=Math.min(h*.463,656),small=Math.min(h*.413,610)
 product(right,second,774,h*.678,small,1)
 product(s,img,304,h*.856,tall)
 function caption(d,x,y,color){
  lettering(d.headline,x,y,411,h*.041,color,ital)
  fine(d.price,x,y+h*.055,340,color,'center',27)
 }
 caption(right,277,h*.295,fg)
 caption(s,807,h*.76,'#fff')
 mark(logo,853,h*.928,235)
 sparkle(98,h*.927,27,'#fff')
}
function whitePoster(s,img,h){
 ctx.fillStyle='#fff'
 ctx.fillRect(0,0,1080,h)
 const height=Math.min(h*.706,s.drink===2?999:1100)
 product(s,img,540,h*.856,height)
}
function echoTitle(i){
 const name=menu[i][3]||menu[i][0]
 return name.replace(/^(Matcha|Cacao|Cà phê) .+$/,'$1').toUpperCase()
}
function echoLine(text,y,height,color){
 ctx.save()
 ctx.translate(94,y)
 if(text==='MATCHA'){
  // Geometric lettering on a common cap line.
  ctx.scale(892/602,height/100)
  ctx.lineWidth=16
  ctx.strokeStyle=color
  const arch='M8 100V50 A42 42 0 0 1 92 50V100 M8 73H92'
  const letters=['M8 100V8H11L50 56L89 8H92V100',arch,
   'M0 8H100 M50 8V100','M50 8A42 42 0 0 0 50 92',
   'M8 0V100 M92 0V100 M8 50H92',arch]
  letters.forEach((path,i)=>{
   ctx.stroke(new Path2D(path))
   ctx.translate(i===3?62:108,0)
  })
 }else{
  ctx.font='600 180px "Segoe UI",sans-serif'
  ctx.textAlign='left';ctx.textBaseline='alphabetic';ctx.fillStyle=color
  const m=ctx.measureText(text)
  ctx.scale(892/Math.max(1,m.width),height/Math.max(1,m.actualBoundingBoxAscent+m.actualBoundingBoxDescent))
  ctx.fillText(text,0,m.actualBoundingBoxAscent)
 }
 ctx.restore()
}
function echoPoster(s,img,logo,h){
 const [,paper,ink]=palettes[s.theme]
 const fg=s.theme?ink:'#223007'
 ctx.fillStyle=s.theme?paper:'#f7eedd'
 ctx.fillRect(0,0,1080,h)
 mark(logo,540,h*.068,Math.min(252,h*.169))
 const small=Math.min(35,h*.024)
 fine(s.tagline,94,h*.147,640,fg,'left',small)
 fine(s.price,986,h*.147,214,fg,'right',small)
 rule(94,h*.176,892,fg)
 const fade=[1,.58,.39,.24,.14,.07]
 const title=s.repeatText.trim().toUpperCase()||echoTitle(s.drink)
 ctx.save()
 fade.forEach((opacity,i)=>{
  ctx.globalAlpha=opacity
  echoLine(title,h*(.195+i*.104),h*.095,fg)
 })
 ctx.restore()
 product(s,img,540,h*.87,Math.min(h*.493,920))
 lettering(s.headline,540,h*.937,900,h*.046,fg,ital)
}
