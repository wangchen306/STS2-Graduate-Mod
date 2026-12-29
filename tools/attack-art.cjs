// v0.5.3. Original attack portraits on the same 256-unit grid as the other cards.
module.exports = ({gold,cream,teal,red,ink,rect,circ,line,star,rot,put,light}) => {
 const blue='#3975a4', slate='#254761', violet='#b696ec', amber='#d68132'
 const accent=(d,c=cream,w=6)=>'<path d="'+d+'" stroke="'+c+'" stroke-width="'+w+'" fill="none"/>'
 const mirror=s=>'<g transform="translate(256) scale(-1 1)">'+s+'</g>'
 const pair=s=>s+mirror(s)

 // A mallet smashes through a calculator.
 const keys=rect(38,154,178,72,cream,12)+rect(50,166,154,26,slate,4)+
  [58,83,108,133,158,183].map(x=>rect(x,203,12,6,teal,2)).join('')
 const impact=line('M93 195L17 168 53 160 20 114 73 138 63 101 107 143 143 107 129 146 181 133 147 168 170 180Z',gold)
 const hammer=rot(rect(114,58,31,178,gold)+rect(110,156,39,83,teal)+line('M111 180L146 164M111 207L148 191')+
  rect(52,33,152,75,red,14)+rect(42,28,32,86,cream)+rect(182,28,32,86,cream)+
  accent('M88 50H150'),-125)

 // An upturned desk sends a coffee cup and loose pages flying.
 const paper=rect(63,38,130,180,cream,5)+rect(84,60,88,27,teal,2)+line('M85 111H170M85 136H155M85 161H170')
 const desk=rot(line('M44 171L31 53H55L76 171ZM180 171L201 53H225L212 171Z',gold)+
  rect(40,137,174,48,amber)+rect(16,166,224,29,gold,7)+rect(94,145,68,12,cream,3),-19)
 const mug=rot(rect(149,91,65,55,teal,21)+rect(50,69,126,104,red,16)+
  line('M50 67Q108 38 176 67Q113 94 50 67Z',cream),42)
 const flip=line('M44 115Q50 35 152 38L150 15 207 51 155 85 154 61Q78 51 44 115Z',red)

 // Disapproving spectacles and a pointed question.
 const glasses=pair(circ(67,156,48,gold)+circ(67,156,35,cream)+circ(78,151,9,ink)+
  accent('M43 150L59 134','#fff',7)+line('M17 76Q50 85 113 108L109 128 32 102Z',slate))+
  line('M115 153Q128 134 141 153M105 222Q128 205 151 222')
 const question=line('M117 9H199Q219 9 219 29V64Q219 84 199 84H165L135 104 138 84H117Q98 84 98 64V29Q98 9 117 9Z',red)+
  accent('M141 35C141 13 181 15 178 35C176 46 159 41 159 55M159 68V69',cream,9)

 // A paper plane overtaking a clock.
 const clock=circ(109,129,93,red)+circ(109,129,75,cream)+
  line('M109 69V78M49 129H58M109 180V189M160 129H169M109 94V129L79 110')+circ(109,129,6,gold)
 const plane=line('M51 158L238 69 191 216 142 184 111 208 105 170Z',teal)+
  line('M51 158L238 69 105 170ZM111 208L119 176 238 69 191 216 142 184Z',cream)+
  line('M119 176L142 184 111 208Z',gold)

 // A forged plot caught under a magnifying glass.
 const plot=rot(rect(35,32,154,190,cream)+rect(52,49,119,24,red,3)+
  rect(54,143,24,51,blue)+rect(94,122,24,72,blue)+rect(134,97,24,97,blue)+line('M49 194H166'),-10)
 const inspect=rot(rect(115,147,30,94,gold)+circ(130,95,72,teal)+circ(130,95,55,cream)+
  line('M97 75L110 62 130 83 151 62 164 75 143 96 164 117 151 130 130 109 110 130 97 117 117 96Z',red),-22)

 // CPU pins, four circuit traces and a lightning bolt.
 const pins=[0,90,180,270].map(a=>rot([73,101,129,157,185].map(x=>rect(x-6,16,12,44,gold,4)).join(''),a)).join('')
 const cpu=pins+rect(40,40,176,176,teal,18)+rect(59,59,138,138,slate,13)+
  pair(accent('M59 93H83V75M59 124H79M59 163H86V181',teal,5))+
  put(light,30,28,.77)+star(203,40,.86)

 // A fountain pen launching from a stack of manuscripts.
 const stack=[198,174,150].map((y,i)=>rect(42-i*7,y,175,33,cream,5)+
  rect(34-i*7,y-3,28,39,[red,blue,teal][i],5)+line('M78 '+(y+16)+'h103')).join('')
 const nib=line('M80 95L128 14 176 95 155 139H101Z',gold)+
  line('M128 15V88M101 139H155V160H101Z',teal)+circ(128,91,10,cream)+
  pair(accent('M59 112L33 84M75 76L61 39M58 134H28',gold,9))

 // A mortarboard on a trophy between laurel branches.
 const laurel=line('M87 215Q23 191 26 104')+
  line('M38 142Q3 136 12 93Q44 109 38 142ZM53 177Q15 186 12 145Q40 147 53 177ZM83 209Q48 227 30 193Q59 181 83 209Z',teal)
 const trophy=pair(laurel)+rect(109,138,38,66,gold)+rect(72,196,112,30,amber)+rect(62,214,132,24,gold)+
  line('M66 77H190Q191 167 128 171Q65 167 66 77Z',gold)+
  line('M82 77L85 107Q128 126 171 107L174 77Z',blue)+
  line('M17 63L128 20 239 63 128 97Z',slate)+line('M128 56L211 71V117')+circ(211,118,9,red)+
  circ(128,139,20,slate)+star(128,139,.56)+accent('M91 125Q94 138 104 145')

 // A three-dimensional cube crushed into a flat coordinate grid.
 const grid=line('M15 199L123 159 243 199 135 239Z',violet)+
  line('M52 186L171 225M88 172L207 212M54 212L160 172M94 225L202 185')
 const cube=line('M35 62L116 24 192 61 192 139 111 177 35 139Z',teal)+
  line('M35 62L111 101 192 61 116 24Z',cream)+line('M111 101L192 61V139L111 177Z',blue)
 const down=line('M166 42H209V123H238L187 191 136 123H166Z',red)+accent('M178 56V115')

 // A final defense on a curtained stage, with a gold microphone.
 const curtain=pair(line('M22 27H105Q95 107 51 133Q78 177 67 224H22Z',red)+
  line('M57 39Q58 101 38 127M38 148L51 213')+rect(16,121,46,22,gold,6))
 const mic=rect(116,151,24,64,gold)+rect(84,208,88,21,gold)+
  line('M75 110V124A53 53 0 0 0 181 124V110')+rect(93,45,70,104,cream,35)+
  line('M96 80H114M96 102H114M98 124H114M142 80H160M142 102H160M142 124H158')+
  pair(accent('M80 53L64 38M74 79L53 75',gold,7))+star(128,20,.52)

 return {
  brute_force:keys+impact+put(hammer,7,-17,.97),
  scrap_everything:desk+flip+put(rot(paper,-26),4,67,.53)+put(mug,71,34,.58),
  advisor_challenge:glasses+question,
  beat_the_deadline:clock+plane+accent('M24 208H76M48 225H99',gold,7),
  fraud_check:plot+put(inspect,60,48,.82),
  full_compute:cpu,
  accumulated_work:stack+nib,
  academic_giant:trophy,
  dimensional_strike:grid+cube+down,
  final_defense:curtain+mic
 }
}
