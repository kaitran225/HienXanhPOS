const paired=i=>i===4||i===15
const hasSet=i=>i>=8&&i<=11
function sceneIcon(i){
 const bg=['faf6ec','928659','191615','385328','9f4217','24351c','e5dabd','587450','255639'][i-7]
 const floor=['21482d','e0c69f','af895f','a89d8d','eeab65','637443','a99e80','80986a','efc686'][i-7]
 return '<svg viewBox="0 0 36 44"><rect width="36" height="44" fill="#'+bg+'"/><path fill="#'+floor+'" d="'+(i===15?'M18 0H36V44H18Z':'M0 28L36 25V44H0Z')+'"/><path fill="#fff5db" d="'+(i===15?'M4 12H16L14 31H6ZM20 17H32L30 36H22Z':'M10 12H26L23 35H13Z')+'"/><path fill="#84964c" d="M10 12H26L25 22H11Z"/></svg>'
}
function ramp(x,y,w,h,...colors){
 const g=ctx.createLinearGradient(x,y,w,h)
 colors.forEach((c,i)=>g.addColorStop(i/(colors.length-1),c))
 return g
}
function ribs(h,pale){
 ctx.fillStyle=pale?'#efe3c5':'#475c2d'
 ctx.fillRect(0,0,1080,h)
 for(let x=-100;x<2600;x+=51){
  ctx.beginPath()
  ctx.moveTo(x,0)
  ctx.bezierCurveTo(x-100,h*.59,x+60,h*.39,x-474,h*.76)
  ctx.lineTo(x-950,h*1.1)
  for(const [width,color] of [[24,'#ffffff33'],[18,pale?'#817863':'#111e10'],[11,'#0002']]){
   ctx.strokeStyle=color;ctx.lineWidth=width;ctx.stroke()
  }
 }
 ctx.fillStyle=ramp(0,0,0,h,'#0004','#0000','#0005','#0000')
 ctx.fillRect(0,0,1080,h)
}
function pairScene(s,img,logo,second,h){
 const green='#254d34',sand='#ffda98'
 ctx.fillStyle=green;ctx.fillRect(0,0,1080,h)
 ctx.fillStyle=sand;ctx.fillRect(540,0,540,h)
 ctx.fillStyle=ramp(0,h*.69,0,h,'#c09650','#ffdfab','#f6c57d')
 ctx.fillRect(0,h*.69,1080,h*.31)
 mark(logo,145,h*.061,188)
 lettering(s.campaign,808,h*.063,420,h*.04,green,ital)
 rule(66,h*.104,408,sand);rule(606,h*.104,408,green)
 for(const slot of [0,1]){
  const item=slot?{...s,...s.second}:s
  const x=slot?794:286,y=h*(slot?.835:.743),ink=slot?green:sand
  const words=item.headline.toUpperCase().trim().split(/\s+/)
  const lines=words.length===1?words:[words.slice(0,Math.ceil(words.length/2)).join(' '),words.slice(Math.ceil(words.length/2)).join(' ')]
  const top=h*(slot?.233:.168)
  lines.forEach((line,j)=>lettering(line,x,top+j*h*.072,426,h*.061,ink,block,-3))
  fine(item.price,x,top+lines.length*h*.069,324,ink,'center',27)
  ellipse(x+42,y+67,249,49,'#46260948')
  ctx.fillStyle=slot?ramp(x-239,0,x+239,0,'#9b612d','#f5c47a','#b37937'):ramp(x-239,0,x+239,0,'#163623','#446741','#163623')
  ctx.fillRect(x-239,y,478,60)
  ellipse(x,y+60,239,57,ctx.fillStyle)
  ellipse(x,y,239,57,slot?'#ffe0a0':'#769058')
  product(item,slot?second:img,x,y+5,Math.min(h*.365,595),slot)
 }
}
function scenePoster(s,img,logo,asset,h){
 const i=s.layout,cream='#fff6df',green='#123f2c'
 if(i===15)return pairScene(s,img,logo,asset,h)
 if(i===7){
  ctx.fillStyle='#f6f3ea';ctx.fillRect(0,0,1080,h)
  mark(logo,164,h*.073,226)
  fine(s.price,1017,h*.073,380,green,'right',34)
  rule(62,h*.138,956,green)
  lettering(s.headline.toUpperCase(),472,h*.284,830,h*.177,'#242421',block,-7)
  if(s.headline.trim()){
   ctx.save();ctx.translate(961,h*.275);ctx.rotate(.16)
   lettering('!',0,0,115,h*.18,green,block);ctx.restore()
  }
  fine(s.tagline,540,h*.435,900,green)
  const tall=s.drink===2?1470:1490
  return product(s,img,540,h*.525+tall*s.scale/100,tall)
 }
 const mirror=i===14,pale=i===13
 let base=h*([.814,.80,.864,.845,.875,.875,.652][i-8])
 const tall=Math.min(h*(mirror?.395:i===10?.546:i===11?.535:i===8?.523:.534),i===8?890:1030)
 if(hasSet(i)){
  const w=asset.width/2,t=asset.height/2
  ctx.imageSmoothingQuality='high'
  ctx.drawImage(asset,(i%2)*w+2,(i>=10?t:0)+2,w-4,t-4,0,0,1080,h)
 }else if(mirror){
  ctx.fillStyle=ramp(0,0,1080,h,'#334c28','#71865b','#394e2a')
  ctx.fillRect(0,0,1080,h)
  ctx.fillStyle=ramp(0,h,1080,h*.46,'#364d35','#699063','#b0c7a2')
  ctx.beginPath();ctx.moveTo(0,h*.45);ctx.lineTo(1080,h*.54);ctx.lineTo(1080,h);ctx.lineTo(0,h);ctx.closePath();ctx.fill()
  ctx.strokeStyle='#f3ffe4aa';ctx.lineWidth=6;ctx.stroke()

 }else ribs(h,pale)
 const striped=i===12||pale
 const ink=pale?green:cream
 if(striped){
  ctx.fillStyle=pale?'#f6edd8':'#152d19'
  ctx.fillRect(0,0,1080,h*.265)
  mark(logo,161,h*.068,196)
  fine(s.price,1015,h*.068,330,ink,'right',31)
  rule(65,h*.115,950,ink)
  lettering(pale?s.headline:s.headline.toUpperCase(),540,h*.184,944,h*.087,ink,pale?ital:block,-4)
  ctx.fillStyle=pale?'#f6edd8':'#152d19'
  ctx.fillRect(0,h*.914,1080,h*.086)
  fine(s.tagline,540,h*.957,880,ink)
 }else{
  ctx.fillStyle=ramp(0,0,0,h*.43,i===10?'#071809fa':'#140d05aa','#110e0800')
  ctx.fillRect(0,0,1080,h*.43)
  if(i===8||mirror){
   mark(logo,540,h*.052,181)
   lettering(s.headline,540,h*.139,927,h*.086,ink,i===8?ital:roman,-4)
   fine(s.tagline,540,h*.221,890,ink,'center',25)
   if(s.price.trim()){
    ellipse(942,h*.327,85,85,cream)
    fine(s.price,942,h*.327,140,green,'center',29)
   }
  }else{
   mark(logo,168,h*.064,194)
   fine(s.price,1015,h*.064,365,ink,'right',32)
   rule(65,h*.116,950,ink)
   const center=i===10
   lettering(i===11?s.headline:s.headline.toUpperCase(),center?540:64,h*.186,949,h*.092,ink,i===11?ital:block,-4,center?'center':'left')
   if(i===9){
    ctx.fillStyle=ramp(0,h*.845,0,h,'#120d0800','#120d08df')
    ctx.fillRect(0,h*.845,1080,h*.155)
    fine(s.tagline,540,h*.935,894,ink)
   }else fine(s.tagline,center?540:68,h*.269,890,ink,center?'center':'left')
  }
 }
 product(s,img,540,base,tall)
}

// Light only the photographed silhouette. Work in normalized cutout coordinates
// so contact, cast shadow and reflection stay attached during drag and export.
function lightProduct(s,photo,{left,top,size},name){
 const i=s.layout,orange=name==='Nước cam'
 const [direction,reach,density,tint]={
  8:[1,.22,.33,'#493518'],9:[1,.53,.65,'#190e08'],
  10:[-1,.66,.56,'#101c17'],11:[1,.59,.56,'#6b2407'],
  12:[-1,.79,.64,'#101905'],13:[-1,.79,.56,'#322612'],
  14:[1,.11,.12,'#183416'],15:[1,.16,.26,'#4b2d10']
 }[i]
 const mask=document.createElement('canvas')
 mask.width=mask.height=512
 const m=mask.getContext('2d',{willReadFrequently:true})
 m.drawImage(photo,0,0,512,512)
 const pixels=m.getImageData(0,0,512,512).data
 let row=511
 while(row>0&&!pixels.subarray(row*2048,(row+1)*2048).some((v,k)=>k%4===3&&v>120))row--
 const foot=(row+.5)/512
 const cx=orange?.378:.5
 ctx.save()
 ctx.translate(left,top);ctx.scale(size,size)
 const res=ctx.getTransform().a
 if(i===14||i===10){
  ctx.save()
  ctx.translate(0,foot*2-.022);ctx.scale(1,-1)
  ctx.globalAlpha=i===14?.68:.19
  ctx.filter='blur('+res*(i===14?.0013:.005)+'px)'
  ctx.drawImage(photo,0,0,1,1)
  ctx.restore()
 }
 if(s.shadow){
  // Project the silhouette away from the key light, softening its far edge.
  m.globalCompositeOperation='source-in'
  const fade=m.createLinearGradient(0,0,0,512*foot)
  fade.addColorStop(0,'#1a100899');fade.addColorStop(1,'#100b06')
  m.fillStyle=fade;m.fillRect(0,0,512,512)
  ctx.save()
  ctx.translate(cx,foot-.008)
  ctx.transform(1,0,-direction*reach,i===15?.054:.125,0,0)
  ctx.globalCompositeOperation='multiply'
  ctx.globalAlpha=density
  ctx.filter='blur('+Math.max(1,res*.006)+'px)'
  ctx.drawImage(mask,-cx,-foot,1,1)
  ctx.restore()
  function contact(x,y,w,h,a){
   ctx.save();ctx.translate(x,y);ctx.scale(w,h)
   const gradient=ctx.createRadialGradient(0,0,0,0,0,1)
   gradient.addColorStop(0,'#100702');gradient.addColorStop(.62,'#170e08d0');gradient.addColorStop(1,'#1c100500')
   ctx.globalAlpha=a*(i===15?.64:1);ctx.globalCompositeOperation='multiply'
   ellipse(0,0,1,1,gradient);ctx.restore()
  }
  contact(cx+direction*.025,foot-.014,.215,.048,.45)
  contact(cx,foot-.012,.143,.022,.86)
  if(orange)contact(.5,.77,.153,.035,.78)
 }
 // Isolate the cup before applying side light, edge bounce and tabletop tint.
 const layer=document.createElement('canvas')
 const n=Math.min(photo.width,Math.ceil(res))
 layer.width=Math.ceil(n*.6);layer.height=Math.ceil(n*.85)
 const g=layer.getContext('2d')
 g.scale(n,n);g.translate(-.2,-.1)
 g.drawImage(photo,0,0,1,1)
 g.globalCompositeOperation='source-atop'
 const side=g.createLinearGradient(.5-direction*.17,.48,.5+direction*.17,.52)
 const strength=[.38,.63,.54,.51,.57,.43,.32,.36][i-8]
 side.addColorStop(0,'#fff2b842')
 side.addColorStop(.2,'#ffda7310')
 side.addColorStop(.39,'#00000000')
 side.addColorStop(.84,'rgba(14,8,3,'+strength+')')
 side.addColorStop(1,tint+'45')
 g.fillStyle=side;g.fillRect(0,0,1,1)
 const bounce=g.createLinearGradient(0,.15,0,foot)
 bounce.addColorStop(0,i===11?'#ffbc532d':'#fff4b916')
 bounce.addColorStop(.42,'#00000000')
 bounce.addColorStop(.93,tint+'31')
 bounce.addColorStop(1,tint+'72')
 g.fillStyle=bounce;g.fillRect(0,0,1,1)
 ctx.drawImage(layer,.2,.1,layer.width/n,layer.height/n)
 ctx.restore()
}
