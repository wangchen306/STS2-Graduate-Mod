// Regenerate the PNG assets with Node.js and sharp. The generated files are included.
const sharp = require('sharp')
const fs = require('node:fs')
const path = require('node:path')
const root = path.join(__dirname,'../Graduate/images')
const dest = name => path.join(root,name+'.png')
const gold='#ffc56b', cream='#fff1c7', teal='#49d7bd', red='#ee654c', ink='#122339'
const svg=(s,w=256,h=w)=>Buffer.from('<svg xmlns="http://www.w3.org/2000/svg" width="'+w+'" height="'+h+'" viewBox="0 0 '+w+' '+h+'">'+s+'</svg>')
const group=(s,t='')=>'<g transform="'+t+'" stroke-linecap="round" stroke-linejoin="round" stroke-width="7" stroke="'+ink+'">'+s+'</g>'
const rect=(x,y,w,h,c,r=8)=>'<rect x="'+x+'" y="'+y+'" width="'+w+'" height="'+h+'" rx="'+r+'" fill="'+c+'"/>'
const circ=(x,y,r,c)=>'<circle cx="'+x+'" cy="'+y+'" r="'+r+'" fill="'+c+'"/>'
const line=(d,c='none')=>'<path d="'+d+'" fill="'+c+'"/>'
const star=(x,y,s)=>'<path transform="translate('+x+' '+y+') scale('+s+')" d="M0 -32Q3 -3 24 0Q3 3 0 32Q-3 3 -24 0Q-3 -3 0 -32" fill="'+gold+'" stroke="none"/>'
const rot=(s,d)=>group(s,'rotate('+d+' 128 128)')
const put=(s,x,y,k)=>group(s,'translate('+x+' '+y+') scale('+k+')')
const sheet=rect(60,38,136,180,cream,4)+rect(79,62,94,23,gold,1)+line('M81 109H173M81 134H173M81 158H148M81 183H123')
const seal=circ(166,168,38,red)+line('M148 169l11 13 25 -28',cream)
const pen=rot(rect(111,38,34,137,red)+line('M111 164L111 187 128 228 145 187 145 164Z',gold)+line('M128 226V191M112 76H145')+rect(109,22,38,28,gold),37)
const book=rect(47,44,162,174,cream,13)+rect(45,30,163,170,'#1e8687',11)+rect(59,30,26,170,gold,2)+line('M167 165v62l-15 -12 -15 12v-62',red)+circ(144,108,38,gold)+line('M144 85v46M120 108h48')
const flask=group(line('M106 45v62L47 191Q33 222 70 222H186Q220 222 208 191L150 107V45Z',cream)+line('M81 141Q105 125 127 141T176 141L207 192Q220 222 186 222H70Q34 222 48 192Z',teal)+rect(92,29,72,28,gold)+circ(122,174,12,cream)+circ(150,195,7,cream))
const screen=rect(113,168,31,51,gold)+rect(76,211,103,17,cream)+rect(22,44,212,135,'#244862')+rect(35,58,186,106,teal,2)+line('M61 91l25 18 -25 19M107 128H156')
const shield=line('M128 23Q168 53 217 56L206 142Q199 196 128 232Q50 193 48 142L38 56Q92 53 128 23Z',teal)+line('M128 45V208Q182 176 185 138L192 73Q162 68 128 45Z','#317388')
const lens=rot(rect(116,146,30,105,gold)+circ(130,95,74,cream)+circ(130,95,55,teal)+line('M100 85Q109 60 136 65'),-37)
const arrows=rot(line('M25 116Q41 22 155 48L160 20 221 90 138 109 148 77Q79 50 25 116Z',teal),8)+rot(line('M25 116Q41 22 155 48L160 20 221 90 138 109 148 77Q79 50 25 116Z',gold),188)
const mail=rect(26,62,206,143,cream)+line('M26 62L128 152 232 62Z',gold)+circ(128,141,21,red)
const watch=circ(128,145,93,red)+line('M126 64Q85 72 70 38Q123 21 130 46Q134 11 184 17Q182 52 144 59Z',teal)+circ(128,144,62,cream)+line('M128 102v42l30 14')
const badge=rect(29,68,198,139,cream)+rect(28,79,200,36,teal)+circ(83,156,25,gold)+line('M133 144h70M133 167h47')+rect(109,37,38,55,red)
const plug=rect(96,20,64,69,cream,2)+line('M117 39v15M140 39v15')+rect(78,79,100,150,teal,13)+circ(128,190,16,gold)+line('M128 136v-30M112 123h32')
const coin=circ(128,128,95,gold)+circ(128,128,71,cream)+line('M94 84L128 120 162 84M128 120V177M94 126H162M94 151H162')
const bars=rect(42,132,43,84,gold)+rect(105,98,43,118,teal)+rect(168,48,43,168,red)+line('M40 103L151 32M110 30L151 32 145 68')
const stack=rot(sheet,-19)+rot(sheet,12)+put(sheet,32,20,.82)
const check=line('M32 132L98 202 225 60 203 37 94 146 57 113Z',teal)
const light=line('M141 13L56 143H113L91 239 208 97H148L180 13Z',gold)
const brush=rot(rect(25,42,206,66,teal)+line('M221 78H244V128H128V166')+rect(106,153,44,77,red),25)
const pipette=rect(101,14,54,124,cream)+rect(89,18,78,31,gold)+rect(54,109,148,50,teal)+[64,99,134,169].map(x=>rect(x,158,18,50,cream)+circ(x+9,227,7,teal)).join('')
const cards={
 lab_strike:rot(pen,-10)+star(65,212,.8),lab_defend:shield+put(book,65,57,.49),
 literature_review:rot(book,-13)+put(lens,72,78,.7),group_meeting:screen+put(bars,49,24,.56),
 draft:rot(sheet,-11)+put(pen,65,59,.8),revision:rot(sheet,13)+seal,
 replicate:put(flask,10,54,.69)+put(flask,78,3,.76),lab_notes:rot(sheet,-10)+put(flask,85,75,.68),
 control_variables:shield+put(flask,61,52,.52),large_sample:bars+put(lens,89,79,.69),
 negative_result:rot(sheet,9)+put(check,18,44,.85),trace_source:rot(sheet,-22)+put(lens,62,34,.86),
 cross_citation:put(sheet,50,48,.6)+arrows,paper_shield:stack+put(shield,68,65,.71),
 appendix:rot(book,-17)+put(sheet,65,-7,.72),magnum_opus:rot(book,12)+star(145,102,1.4)+star(58,40,.7),
 crowded_desk:put(screen,35,1,.77)+put(stack,-5,55,.75)+put(book,120,106,.56),
 hard_binding:shield+put(rot(book,19),35,24,.77),format_brush:brush,point_by_point:mail+put(pen,74,-8,.78),
 bulletin:rot(mail,-16)+put(light,80,3,.61),batch_submission:rot(stack,-9)+put(mail,38,63,.78),
 reimbursement:coin+put(light,75,48,.8)
}
const relics={senior_drive:rot(plug,31),legacy_disk:rot(rect(41,22,173,213,'#27405b',22)+circ(127,106,63,teal)+circ(127,106,22,cream)+line('M126 115L182 195H147Z',gold)+circ(77,199,10,red),-14),multi_pipette:rot(pipette,23),tomato_clock:watch,red_pen:pen,remote_access:badge+put(lens,94,64,.61),citation_manager:book+put(arrows,83,77,.72),second_monitor:put(screen,0,0,.78)+put(screen,67,60,.75),lab_pass:rot(badge,-22)}
const additions=require('./lab-art.cjs')({gold,cream,teal,red,ink,group,rect,circ,line,star,rot,put,
 sheet,seal,pen,book,flask,screen,shield,lens,arrows,mail,watch,badge,plug,coin,bars,stack,check,light,pipette})
const newPowers={lab_script_power:additions.automation,exhibition_power:additions.paper_exhibition,
 acceptance_power:additions.acceptance_letter,working_code_power:additions.working_code}
const researchPowers={
 research_progress_power:flask+star(183,58,1.2),
 parameter_power:rect(28,28,200,200,'#20536a',40)+line('M56 75H200M56 128H200M56 181H200')+circ(99,75,21,teal)+circ(157,128,21,gold)+circ(85,181,21,red),
 senior_drive_power:relics.senior_drive+star(185,61,1),
 legacy_disk_power:relics.legacy_disk+star(198,49,.95)
}
const powers={negative_power:cards.negative_result,desk_power:cards.crowded_desk,reimbursement_power:cards.reimbursement,...newPowers,...researchPowers}
function art(body,i){
 const col=['#a24933','#006d71','#4d447b','#25608b'][i%4]
 let s='<defs><radialGradient id="g"><stop stop-color="'+col+'"/><stop offset="1" stop-color="#101d32"/></radialGradient></defs>'+rect(0,0,1000,760,'url(#g)',0)
 for(let j=0;j<30;j++)s+='<path fill="#fff8d5" opacity=".06" transform="rotate('+j*12+' 500 380)" d="M500 380L468 -320H528Z"/>'
 for(const r of [293,315,406])s+='<circle cx="500" cy="380" r="'+r+'" stroke="#eecb91" stroke-width="4" stroke-dasharray="'+(r===315?'9 16':'10000 1')+'" fill="none" opacity=".45"/>'
 for(let j=0;j<29;j++)s+=star((j*167+i*223)%995,(j*89+i*131)%730,.3+j%4*.28)
 s+=put(body,130,18,2.85)+star(222,213,1.9)+star(792,586,1.4)
 return svg(s,1000,760)
}
const save=async (data,name,w,h=w)=>sharp(data).resize(w,h).png().toFile(dest(name))
async function writePortrait(name,body,index){
 const src=art(body,index)
 await save(src,'card_portraits/big/'+name,1000,760)
 await save(src,'card_portraits/'+name,250,190)
}
async function writeCardArt(onlyNew){
 for (const [i,[name,body]] of Object.entries({...cards,...additions}).entries()){
  if(onlyNew && !(name in additions))continue
  await writePortrait(name,body,i)
 }
}
async function tierArt(){
 const {cards:tiers,potions}=require('./tier-art.cjs')({gold,cream,teal,red,ink,rect,circ,line,star,rot,put,
   sheet,seal,pen,book,flask,screen,shield,lens,arrows,mail,watch,badge,bars,stack,check,light})
 for(const [i,[name,body]] of Object.entries(tiers).entries()){
  await writePortrait(name,body,i+54)
 }
 const guidance=svg(group(tiers.senior_guidance))
 await save(guidance,'powers/guidance_power',64)
 await save(guidance,'powers/big/guidance_power',256)
 for(const dir of ['large','outline'])fs.mkdirSync(path.join(root,'potions',dir),{recursive:true})
 for(const [name,body] of Object.entries(potions)){
  const img=svg(group(body))
  await save(img,'potions/'+name,96)
  await save(img,'potions/large/'+name,256)
  await sharp(img).resize(96).linear([0,0,0,1],[7,14,27,0]).png().toFile(dest('potions/outline/'+name))
 }
}
async function updateArt(){
 const update=require('./update-art.cjs')({gold,cream,teal,red,ink,rect,circ,line,star,rot,put,shield,light,flask})
 for(const [i,[name,body]] of Object.entries(update.cards).entries()){
  await writePortrait(name,body,i+71)
 }
 for(const [name,body] of Object.entries(update.powers)){
  const img=svg(group(body))
  await save(img,'powers/big/'+name,256)
  await save(img,'powers/'+name,64)
 }
}
async function attackArt(){
 const attacks=require('./attack-art.cjs')({gold,cream,teal,red,ink,rect,circ,line,star,rot,put,light})
 for(const [i,[name,body]] of Object.entries(attacks).entries()){
  await writePortrait(name,body,i+81)
 }
}
async function main(){
 if(process.argv.includes('--v053'))return attackArt()
 if(process.argv.includes('--v052'))return updateArt()
 if(process.argv.includes('--tiers'))return tierArt()
 if(process.argv.includes('--research')){
  for(const [name,body] of Object.entries(researchPowers)){
   const img=svg(group(body))
   await save(img,'powers/big/'+name,256)
   await save(img,'powers/'+name,64)
  }
  return
 }
 if(process.argv.includes('--new')){
  await writeCardArt(true)
  for(const [name,body] of Object.entries(newPowers)){
   const img=svg(group(body))
   await save(img,'powers/big/'+name,256)
   await save(img,'powers/'+name,64)
  }
  return
 }
 await tierArt()
 await updateArt()
 await attackArt()
 const full=dest('scholar')
 for(const [name,width] of [['battle',267],['merchant',246],['camp',230]])await sharp(full).resize(width).toFile(dest('charui/'+name))
 const face=await sharp(full).extract({left:387,top:0,width:475,height:475}).resize(420).png().toBuffer()
 const medallion=svg(circ(210,210,204,gold)+circ(210,210,189,'#1f4956')+star(58,164,1.2),420)
 const mask=svg(circ(210,210,194,'white'),420)
 const avatar=await sharp(face).composite([{input:mask,blend:'dest-in'}]).png().toBuffer()
 const icon=await sharp(medallion).composite([{input:avatar}]).png().toBuffer()
 await save(icon,'charui/portrait',128)
 await save(icon,'charui/marker',128)
 await save(svg(circ(210,210,209,ink),420),'charui/portrait_outline',128)
 await save(icon,'../mod_image',420)
 const sel=await sharp(full).extract({left:404,top:0,width:477,height:705}).resize(122,180).png().toBuffer()
 const frame=svg(group(rect(4,4,124,187,gold,18)+rect(9,9,114,177,'#1f4956',14)),132,195)
 const pic=await sharp(frame).composite([{input:sel,gravity:'centre'}]).png().toBuffer()
 await save(pic,'charui/select',132,195)
 await sharp(pic).greyscale().toFile(dest('charui/select_locked'))
 await writeCardArt(false)
 for(const [folder,list,size] of [['powers',powers,64],['relics',relics,94]]){
  for(const [name,body] of Object.entries(list)){
   const img=svg(group(body))
   await save(img,folder+'/big/'+name,256)
   await save(img,folder+'/'+name,size)
   if(folder==='relics')await sharp(img).resize(size).linear([0,0,0,1],[7,14,27,0]).png().toFile(dest(folder+'/'+name+'_outline'))
  }
 }
 await save(svg(group(cards.literature_review)),'charui/overnight',256)
 for(const size of [24,74])await save(svg(group(circ(128,128,121,teal)+circ(128,128,96,'#1f4956')+light)),'charui/'+(size===24?'text':'big')+'_energy',size)
 let bg='<defs><radialGradient id="g" cx=".7" cy=".39" r=".65"><stop stop-color="#b8733a"/><stop offset=".35" stop-color="#214654"/><stop offset="1" stop-color="#081322"/></radialGradient></defs>'+rect(0,0,1920,1080,'url(#g)',0)
 for(let i=0;i<146;i++)bg+='<path d="M1310 444L1240 -625H1280Z" fill="#ffdb83" opacity=".046" transform="rotate('+i*2.466+' 1310 444)"/>'
 for(const r of [344,362,440,487,500,534])bg+='<circle cx="1310" cy="444" r="'+r+'" stroke="#eebb66" opacity=".47" stroke-dasharray="'+(r===487?'5 19':'9999 1')+'" stroke-width="3" fill="none"/>'
 for(let i=0;i<154;i++)bg+=star((i*173)%1920,(i*239)%1080,.1+i%7*.12)
 bg+='<rect x="0" width="830" height="1080" fill="#0b1727" opacity=".55"/>'
 await save(svg(bg,1920,1080),'charui/study',1920,1080)
}
main().catch(err=>{console.error(err);process.exitCode=1})
