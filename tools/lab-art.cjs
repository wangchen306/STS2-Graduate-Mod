// Original lab equipment and stationery for the expanded card pool. 256-unit drawing space.
module.exports = ({gold,cream,teal,red,ink,rect,circ,line,star,rot,put,sheet,pen,book,flask,screen,
  shield,lens,arrows,mail,watch,badge,plug,coin,bars,stack,check,light,pipette}) => {
 const blue='#427794',dark='#214963',mint='#b6f6d9',purple='#9265bd'
 const tube=(x,c,h)=>line('M'+x+' 71v101a15 15 0 0 0 30 0V71Z',cream)+
  line('M'+x+' '+h+'v'+(172-h)+'a15 15 0 0 0 30 0v-'+(172-h)+'Z',c)+rect(x-4,58,38,14,gold,5)
 const rack=rect(19,96,218,16,dark)+[teal,red,purple,gold].map((c,i)=>tube(36+i*51,c,121-9*i)).join('')+
  rect(20,143,217,21,cream)+rect(24,161,16,45,teal)+rect(216,161,16,45,teal)+rect(11,204,234,14,gold)
 const clip=rect(36,29,184,204,teal,17)+rect(50,46,156,169,cream,3)+rect(82,21,92,39,gold)+circ(128,32,7,cream)
 const chart=rect(17,43,222,156,cream)+rect(13,31,230,20,teal)+rect(13,194,230,20,teal)+
  line('M48 65V168H211M61 159Q123 155 135 104T214 64', 'none')
 const tickList=[84,129,174].map(y=>rect(67,y,23,23,teal,2)+line('M73 '+(y+8)+'l9 10 19-23M113 '+(y+11)+'h66')).join('')
 const gear=circ(128,128,80,gold)+Array.from({length:8},(_,i)=>rot(rect(106,28,44,43,gold,5),45*i)).join('')+
  circ(128,128,58,cream)+circ(128,128,31,teal)
 const moon=line('M156 21C42 12 6 139 71 201S228 211 236 128C167 170 90 83 156 21Z',gold)+star(193,70,1.1)
 const ribbon=line('M86 150L56 230 94 212 109 245 139 175 154 240 172 210 213 224 176 138Z',red)+
  circ(128,105,84,gold)+circ(128,105,63,dark)+star(128,105,1.52)
 const folder=rect(18,51,220,161,red,14)+rect(18,38,96,44,gold)+put(sheet,9,-1,.83)+
  line('M16 103H240L220 221H38Z',gold)+rect(87,123,82,30,cream,6)
 const clock=circ(128,128,98,teal)+circ(128,128,78,cream)+line('M128 77v55l37 23')+
  [0,90,180,270].map(d=>rot(rect(124,52,8,13,gold),d)).join('')+circ(128,132,10,red)
 const key=rot(circ(77,75,52,gold)+circ(77,75,24,cream)+line('M97 123l96 93 34-34-26-26-14 14-12-12 11-11-42-43Z',gold),-16)
 const wrench=line('M76 105Q25 99 35 38L72 70 90 50 61 18Q131 4 125 72L222 170Q249 209 212 229Q187 243 163 203Z',teal)+circ(201,201,11,cream)
 const radar=circ(128,128,103,cream)+circ(128,128,90,teal)+circ(128,128,60,'none')+circ(128,128,30,'none')+
  line('M128 37V219M37 128H219M128 128L172 50A90 90 0 0 1 217 118Z',gold)+circ(78,166,11,red)+circ(177,93,10,red)
 const grid=rect(20,30,216,190,cream)+Array.from({length:12},(_,i)=>rect(36+48*(i%4),46+56*Math.floor(i/4),35,40,[gold,teal,blue,red][(i+Math.floor(i/4))%4],4)).join('')
 const desk=rect(14,162,228,26,cream)+rect(28,191,24,42,dark)+rect(192,191,24,42,dark)
 const list=clip+tickList
 const envelope=circ(129,53,32,red)+line('M129 38v16m0 10v1')+put(mail,11,30,.92)
 const slides=rect(22,32,208,157,cream)+rect(20,25,212,31,teal)+line('M45 79h66m-66 22h44m-44 22h63m-63 22h39')+
  put(bars,99,40,.55)+rect(17,185,220,17,gold)+line('M96 204L69 228M159 204L186 228')
 const mug=line('M150 109Q237 76 219 139Q207 170 170 169',cream)+rect(54,84,126,115,teal,22)+
  circ(115,140,30,cream)+line('M82 64q-20-20 2-39M125 62q18-24 1-44')
 const person=circ(128,78,47,cream)+line('M45 221V190C48 117 199 117 212 190V221Z',blue)+line('M93 143L127 187 162 143',gold)
 const die=rot(rect(32,32,192,192,cream,31)+[[77,77],[77,179],[179,77],[179,179],[128,128]].map(([x,y])=>circ(x,y,18,red)).join(''),-12)
 const staple=rot(line('M35 163L64 136H198L224 163 211 196H50Z',dark)+rect(28,143,200,22,cream)+
  line('M32 149Q22 101 69 96L197 33 219 67 75 145Z',red)+circ(54,128,10,gold),10)
 const drawer=rect(31,26,194,182,blue)+rect(44,43,168,59,cream)+rect(102,65,50,14,gold)+
  line('M44 117H213L236 177H18Z',dark)+put(sheet,68,88,.48)+rect(17,165,222,67,teal)+rect(103,186,50,13,gold)
 return {
  parallel_test:rack+star(97,30,.8)+star(182,30,.65),
  pilot_study:put(radar,6,0,.85)+put(flask,110,95,.61),
  troubleshooting:rot(wrench,4)+put(gear,108,-6,.56),
  reproduction:put(sheet,-14,12,.79)+put(sheet,75,4,.8)+put(arrows,46,79,.69),
  significance:chart+circ(143,84,11,red)+circ(93,153,9,teal)+star(184,49,1.3),
  parameter_tweak:rect(34,31,188,197,dark,17)+[0,1,2].map((i)=>line('M'+(77+51*i)+' 54v151')+rect(58+51*i,[85,153,58][i],38,34,[teal,gold,red][i],6)).join(''),
  overnight_run:put(moon,12,-4,.82)+put(screen,42,75,.78)+put(mug,-4,108,.6)+star(209,58,.85),
  automation:put(screen,-3,-1,.89)+put(gear,94,93,.66),
  grid_search:rot(grid,6)+put(lens,79,54,.79),
  saddle_stitch:put(stack,19,43,.82)+put(staple,-9,-21,1.04),
  revise_tomorrow:rot(sheet,-9)+put(clock,83,86,.68)+put(pen,75,-6,.64),
  poster_session:slides+put(person,125,77,.68),
  figure_captions:put(chart,5,1,.8)+put(pen,88,39,.7)+line('M42 200h111m-111 21h79'),
  restore_backup:rot(folder,-8)+put(arrows,93,71,.68),
  bottom_drawer:drawer+put(key,132,117,.48),
  deep_dive:put(book,-19,13,.81)+put(lens,74,60,.75)+star(169,139,.74),
  extension_request:put(clock,0,1,.91)+put(shield,100,85,.63),
  paper_exhibition:put(slides,-4,24,.87)+put(ribbon,101,-8,.63),
  extra_trial:put(flask,10,19,.94)+put(rot(pipette,23),77,-22,.62)+star(68,75,1),
  reminder_mail:envelope+put(clock,123,113,.52),
  similarity_report:rot(sheet,-16)+put(sheet,63,9,.8)+put(lens,81,88,.62),
  preflight_check:list+put(pen,86,53,.73),
  editor_letter:rot(mail,11)+put(pen,23,-11,.81)+star(194,62,1),
  reviewer_two:put(person,-14,-3,.86)+put(stack,90,63,.73)+put(pen,91,66,.76)+circ(77,77,12,red)+circ(116,77,12,red)+line('M89 77H104'),
  acceptance_letter:rot(mail,-9)+put(ribbon,95,52,.69),
  collected_works:put(rot(book,-12),-21,19,.74)+put(book,39,19,.9)+put(ribbon,117,-6,.54),
  special_issue:put(book,2,13,.92)+put(envelope,86,66,.72)+star(186,42,1.1),
  clear_desk:desk+put(mug,2,17,.7)+put(folder,105,41,.56)+star(177,39,1.12)+star(64,35,.69),
  roll_call:put(badge,1,-8,.82)+put(die,84,79,.68),
  stipend_advance:put(coin,-8,-1,.86)+put(watch,114,122,.53)+put(light,57,51,.76),
  working_code:put(screen,3,0,.89)+put(rot(plug,30),104,94,.61)+put(check,38,27,.52)
 }
}
