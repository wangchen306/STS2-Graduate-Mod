// v0.5.2. All drawings share the 256-unit icon grid from art.cjs.
module.exports = ({gold,cream,teal,red,ink,rect,circ,line,star,rot,put,shield,light,flask}) => {
 const blue='#3975a4', slate='#254761', violet='#b696ec'
 const soundLines=d=>'<path d="'+d+'" stroke="'+gold+'" stroke-width="6" fill="none"/>'

 // A booking terminal with a clock face and an oversized mouse pointer.
 const terminal=rect(78,148,53,46,blue)+rect(33,189,144,23,cream)+
  rect(12,38,191,131,cream,15)+rect(26,53,163,100,slate)+
  circ(99,103,42,teal)+line('M99 73V103L80 114')+circ(99,103,6,gold)+
  line('M135 115L233 158 192 170 223 211 198 228 171 186 149 218Z',gold)+
  soundLines('M203 107L228 88M214 129L241 122M186 86L195 68')

 // Gauge with a check mark stamped across its lower right edge.
 const gauge=circ(115,123,97,blue)+circ(115,123,81,cream)+
  line('M49 128A66 66 0 0 1 82 66L96 91A37 37 0 0 0 78 128Z',teal)+
  line('M82 66A66 66 0 0 1 148 66L134 91A37 37 0 0 0 96 91Z',gold)+
  line('M148 66A66 66 0 0 1 181 128H152A37 37 0 0 0 134 91Z',red)+
  line('M107 136L146 74 123 144Z',red)+circ(115,136,13,ink)+rect(80,160,70,15,slate)+
  circ(187,183,51,teal)+line('M155 181L177 206 220 160 208 150 177 184 166 170Z',cream)

 // Each review shows the verdict, but the names are blacked out.
 const review=(c,verdict)=>rect(56,27,144,195,cream,9)+rect(69,43,118,40,c,6)+
  rect(82,58,92,10,ink,3)+line('M79 103H178M79 121H148')+circ(128,169,35,c)+verdict
 const yes=review(teal,line('M108 169L122 183 148 154'))
 const no=review(red,line('M112 153L144 185M144 153L112 185'))
 const blind=put(rot(yes,-10),-35,15,.84)+put(rot(no,10),75,15,.84)

 // Two questions travel in opposite directions.
 const question=(x,y)=>line('M'+x+' '+y+'c0-29 46-29 46 0q0 15-22 23v10')+circ(x+24,y+51,5,ink)
 const reply=line('M42 24H138Q163 24 163 49V110Q163 133 138 133H90L44 165 49 133H42Q17 133 17 110V49Q17 24 42 24Z',cream)+
  question(62,61)+line('M123 108H214Q239 108 239 133V194Q239 217 214 217L217 244 175 217H123Q98 217 98 194V133Q98 108 123 108Z',teal)+
  question(145,145)+line('M180 57H203V41L237 68 203 95V79H180ZM77 211H54V227L20 200 54 173V189H77Z',gold)

 // Practice on a stage with a double-play button on the lectern.
 const podium=line('M86 119Q83 80 135 67')+rot(rect(110,44,82,34,teal,16)+circ(180,61,26,cream),-9)+
  soundLines('M214 69L238 66M215 85L239 96M209 51L226 36')+
  line('M55 126H201L188 216H68Z',blue)+rect(29,105,198,29,gold)+rect(46,210,164,23,cream)+
  line('M87 149L128 174 87 199ZM131 149L172 174 131 199Z',cream)

 // A long roll curls over a printed booklet.
 const scroll=rect(15,64,124,132,teal,8)+rect(29,65,17,130,blue,2)+line('M60 86H119M60 106H115')+
  line('M80 27H207Q235 27 235 55V72H196V207Q196 231 174 231H55L78 207V58Q78 44 54 44Z',gold)+
  line('M68 27H209Q184 27 184 54V207Q184 231 161 231H56Q82 231 82 207V57Q82 44 68 44Z',cream)+
  line('M68 27Q43 27 43 58V62H83V55Q83 27 68 27ZM34 191H141Q137 223 161 231H56Q34 231 34 191Z',gold)+
  line('M101 57H165M101 78H156M101 99H165M101 120H141M101 141H165M101 162H134')+
  put(shield,114,105,.58)

 const archive=rect(41,73,164,140,slate)+put(rot(flask,12),74,0,.58)+
  line('M22 104H234L213 224H43Z',gold)+rect(78,120,100,34,cream)+line('M100 137H156')+
  line('M105 32Q44 37 38 89L13 75 28 142 91 108 66 99Q64 63 105 32Z',teal)+
  line('M88 166L58 186 88 206ZM122 166L92 186 122 206Z',blue)

 const notebook=rect(39,26,175,206,blue,14)+rect(50,26,164,195,cream,10)+
  [56,97,138,179].map(y=>rect(26,y,36,13,gold,5)).join('')+
  rect(80,53,112,59,teal)+line('M136 67V98M120 82H152')+
  rect(80,130,112,59,red)+line('M120 160H152')
 const pencil=rot(rect(112,17,32,150,red)+rect(111,41,34,19,gold,2)+
  line('M112 167L128 211 144 167Z',gold)+line('M123 197H133L128 211Z',ink),34)

 const alarm=line('M67 195L50 228H79L90 205M189 195L206 228H177L166 205',gold)+
  line('M68 19Q20 8 11 66L25 78 81 31ZM188 19Q236 8 245 66L231 78 175 31Z',red)+
  rect(107,17,42,34,gold)+circ(128,134,97,red)+circ(128,134,78,cream)+
  line('M128 64V74M66 134H77M180 134H190M128 190V201')+put(light,63,68,.51)

 const volume=(x,y,c,n)=>rect(x,y,61,223-y,c,9)+rect(x+1,y+15,59,10,cream,2)+
  rect(x+1,193,59,12,cream,2)+Array.from({length:n},(_,i)=>
   '<rect x="'+(x+26+16*i-(n-1)*8)+'" y="'+(y+44)+'" width="9" height="27" rx="3" fill="'+ink+'" stroke="none"/>').join('')
 const series=volume(23,104,teal,1)+volume(96,71,gold,2)+volume(169,35,violet,3)+
  line('M28 78Q58 23 96 34L95 14 147 42 95 66 96 51Q57 48 28 78Z',red)

 return {
  cards:{
   machine_time:rot(terminal,-6)+star(156,32,.72),
   midterm_check:gauge+star(204,44,.98),
   double_blind_review:blind,
   reverse_defense:reply,
   mock_defense:podium+star(48,62,1),
   long_appendix:rot(scroll,-6),
   retrospective_study:archive+star(213,62,.86),
   tracked_changes:rot(notebook,-9)+put(pencil,94,54,.87),
   deadline_pressure:rot(alarm,10)+star(224,171,.85),
   research_series:series+star(235,27,.62)
  },
  powers:{tracked_changes_power:notebook,deadline_pressure_power:alarm,research_series_power:series}
 }
}
