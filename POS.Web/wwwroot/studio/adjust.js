// Sharpness, vibrance, contrast, separation, transition position within the square cutout.
const grades={
 'Matcha nước dừa':[18,10,6,0,.49],
 'Matcha latte':[62,65,39,85,.49],
 'Cà phê sữa đá':[54,56,36,22,.39],
 'Nước cam':[56,62,34,0,.5],
 'Bạc xỉu':[32,39,32,0,.48],
 'Cà phê đen đá':[50,56,21,27,.36],
 'Cà phê sữa tươi':[61,60,34,88,.52],
 'Cacao latte':[55,52,34,70,.60],
 'Cacao sữa đá':[49,58,35,27,.40],
 'Lipton chanh':[58,61,34,0,.5],
 'Soda chanh':[57,39,25,0,.5],
 'Coca hoặc Pepsi (chưa xác nhận)':[54,57,26,0,.5]
}
// Lift midtones while retaining blacks and leaving room for ice highlights.
const brightness={
 'Matcha nước dừa':12,
 'Matcha latte':24,'Cà phê sữa đá':49,'Bạc xỉu':49,'Cà phê đen đá':28,
 'Cà phê sữa tươi':29,'Cacao latte':38,'Cacao sữa đá':45,'Lipton chanh':30,
 'Nước cam':9,'Soda chanh':66,'Coca hoặc Pepsi (chưa xác nhận)':56
}
const sliders=['sharpness','vibrance','contrast','separation','brightness']
function preset(name){
 const values=grades[name]||[50,28,15,0,.5]
 return Object.fromEntries(sliders.map((k,i)=>[k,k==='brightness'?brightness[name]??0:values[i]]))
}
function settings(s){
 const name=menu[s.drink][0]
 return {enabled:true,...preset(name),...s.adjustments[name]}
}
function smooth(x){
 x=Math.min(1,Math.max(0,x))
 return x*x*(3-2*x)
}
// Cache the clean photo and its blur, never filter a previous edit.
const photoCaches=[null,null]
function preparePhoto(img,n){
 const photo=document.createElement('canvas')
 photo.width=photo.height=n
 const g=photo.getContext('2d',{willReadFrequently:true})
 g.imageSmoothingQuality='high'
 g.drawImage(img,0,0,n,n)
 const raw=g.getImageData(0,0,n,n)
 g.clearRect(0,0,n,n)
 g.filter='blur('+Math.max(1,n/760)+'px)'
 g.drawImage(img,0,0,n,n)
 g.filter='none'
 return {img,n,photo,g,raw:raw.data,blur:g.getImageData(0,0,n,n).data,output:g.createImageData(n,n)}
}
function adjustedPhoto(s,img,size,slot=0){
 const opt=settings(s)
 if(!opt.enabled||!sliders.some(k=>opt[k]))return img
 const n=Math.min(img.width,slot===null?size:Math.round(size*ctx.canvas.height/s.format))
 const preview=slot!==null&&ctx.canvas===canvas
 let cache=preview?photoCaches[slot]:null
 if(cache?.img!==img||cache.n!==n)cache=preparePhoto(img,n)
 if(preview)photoCaches[slot]=cache
 const {raw,blur,output,photo,g}=cache
 const key=JSON.stringify(opt)
 if(cache.key===key)return photo
 const name=menu[s.drink][0],matcha=name==='Matcha latte'
 const boundary=grades[name]?.[4]??.5
 const darkMilk=name==='Cà phê sữa tươi'
 const soda=name==='Soda chanh'
 const lift=opt.brightness/100
 const sharp=opt.sharpness/65,vivid=opt.vibrance/80,contrast=opt.contrast/160,depth=opt.separation/100
 const dst=output.data
 for(let y=0,i=0;y<n;y++){
  const mix=smooth((y/n-boundary+.105)/.21)
  for(let x=0;x<n;x++,i+=4){
   if(!raw[i+3])continue
   const r=raw[i],green=raw[i+1],b=raw[i+2]
   const l=.2126*r+.7152*green+.0722*b
   const soft=.2126*blur[i]+.7152*blur[i+1]+.0722*blur[i+2]
   // Limit enhancement at the transparent silhouette and on noisy flat areas.
   const delta=l-soft
   const detail=Math.min(16,Math.max(-16,delta))*smooth(Math.abs(delta)/6)*sharp*smooth((blur[i+3]-180)/75)
   const chroma=Math.max(r,green,b)-Math.min(r,green,b)
   const light=smooth((l-20)/170)
   const upper=(1-mix)*depth*(1-light*.83)
   const milk=mix*depth*(darkMilk?smooth((l-9)/90):light)
   const leaf=matcha?smooth((green-b-8)/41)*(1-mix)*(1-light*.60):0
   const water=soda?1-smooth((chroma-29)/42):0
   const clear=water*lift
   const lime=soda?(1-water)*lift:0
   const sat=(1+vivid*(1-chroma/270)+upper*.27)*(1-milk*.60)*(1-clear*.94)
   const mid=4*(l/255)*(1-l/255)
   const boost=mid*lift*(72+water*19)*smooth(l/79)
     *(soda?.60+.40*smooth((y/n-.24)/.13):1)
   // Protect bright ice and milk while lifting the body of darker drinks.
   const highlight=soda?1:1-.72*smooth((l-147)/85)
   const tone=l+detail+(boost+(l-122)*contrast*mid*(1-clear*.72))*highlight
     +milk*(255-l)*(darkMilk?.72:.59)-upper*l*.14
   const richness=darkMilk?vivid*(1-mix)*smooth(l/88):0
   dst[i]=tone+(r-l)*sat-leaf*(42*vivid+depth*27)+richness*23-lime*21
   dst[i+1]=tone+(green-l)*sat+leaf*20*vivid+milk*6+lime*7
   dst[i+2]=tone+(b-l)*sat+milk*9+leaf*depth*32
   dst[i+3]=raw[i+3]
  }
 }
 g.putImageData(output,0,0)
 cache.key=key
 return photo
}

