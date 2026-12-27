// Artwork for the journal cards and the four drinks. Coordinates match art.cjs.
module.exports=({gold,cream,teal,red,ink,rect,circ,line,star,rot,put,sheet,seal,pen,book,flask,
  screen,shield,lens,arrows,mail,watch,badge,bars,stack,check,light})=>{
 const blue='#469bd2', lilac='#c2a1ed', brown='#9f5135'
 const up=line('M39 122L128 28 217 122H168V222H88V122Z',teal)
 const down=rot(up.replace(teal,red),180)
 const moon=line('M168 20A102 102 0 1 0 233 164A92 92 0 0 1 168 20Z',gold)
 const mortar=line('M77 110V166Q125 202 179 166V110Z',ink)+line('M12 93L128 43 244 93 128 143Z',teal)+line('M128 93L214 124V182')+circ(214,182,12,gold)
 const calendar=rect(31,51,194,172,cream,15)+rect(31,51,194,48,red)+[70,178].map(x=>rect(x,23,16,55,gold)).join('')+
    [65,126,187].map(x=>circ(x,130,12,teal)+circ(x,184,12,red)).join('')
 const water=rect(98,25,60,42,blue)+line('M98 62H158L178 94V211Q178 230 156 230H100Q78 230 78 210V94Z','#96ecf0')+
    rect(76,111,104,74,cream)+line('M128 123Q87 174 128 174Q168 174 128 123Z',blue)+line('M96 202H160M99 90H113')
 const plot=rect(32,24,184,196,cream)+line('M64 63V180H183')+line('M64 162L119 111 140 135 187 69')+
    circ(119,111,11,red)+circ(140,135,11,teal)+circ(187,69,11,gold)
 const scissors=rot(circ(74,191,34,red)+circ(182,191,34,red)+circ(74,191,14,cream)+circ(182,191,14,cream)+
    line('M94 166L185 24Q202 58 114 177Z',cream)+line('M162 166L71 24Q54 58 142 177Z',cream)+circ(128,127,12,gold),29)
 const ballot=rect(33,104,190,124,blue)+rect(24,88,208,52,teal)+line('M59 118H197')+
    put(rot(sheet,-9),63,2,.52)+put(check,78,21,.39)+rect(79,161,100,42,cream)
 const cards={
  conference_water:put(rot(badge,-13),-5,51,.79)+put(rot(water,14),52,-8,1.01),
  redraw_figure:rot(plot,-8)+put(pen,85,58,.74),
  extra_control:put(flask,-12,18,.74)+put(flask.replace(teal,red),84,73,.68)+put(check,113,-2,.53),
  senior_guidance:put(book,-10,48,.8)+put(mortar,74,-9,.7)+put(up,122,124,.47),
  overnight_polish:put(moon,-3,-5,.85)+put(rot(sheet,8),62,68,.73)+put(pen,107,68,.64)+star(167,56,.83),
  major_revision:rot(calendar,-10)+put(up,93,71,.72)+star(196,51,.9),
  advisor_signature:rot(sheet,-10)+seal+put(pen.replace(red,teal),55,-1,.84)+star(186,43,.71),
  short_report:put(rot(sheet,-12),-5,22,.91)+put(scissors,67,27,.83),
  let_it_go:put(rot(mortar,-14),5,-13,.92)+put(down,88,67,.75),
  safe_journal:put(rot(book,-9),-1,8,.9)+put(shield,71,66,.77)+put(check,107,99,.48),
  lower_expectations:put(bars,1,29,.86)+put(rot(down,26),34,-6,.85),
  split_project:put(flask,6,84,.64)+put(flask.replace(teal,lilac),109,84,.64)+put(scissors,39,-12,.69),
  graduate_first:put(mortar,-5,-13,1)+put(light,61,83,.69)+star(40,188,.83),
  journal_finder:put(rot(book,-12),-2,11,.8)+put(lens,59,33,.78)+put(star(120,112,1.1),54,24,.78),
  borrow_experiment:put(flask,-9,65,.7)+put(flask.replace(teal,gold),96,13,.68)+put(arrows,16,6,.87),
  group_vote:ballot+star(208,59,.85),
  ranking_update:put(screen,3,6,.97)+put(up,34,44,.51)+put(down,95,43,.51)
 }
 const coffee=rect(155,87,78,89,gold,27)+rect(170,107,45,49,ink)+rect(37,65,148,158,brown,30)+
    rect(27,43,170,43,cream,15)+rect(38,110,145,78,gold)+rot(circ(110,148,31,brown)+line('M110 117Q93 141 110 149T110 179'),-20)+
    line('M60 200H87M69 59H110')
 const thermos=rect(144,68,72,108,gold,26)+rect(166,88,30,69,ink,12)+rect(52,46,129,192,teal,22)+
    rect(46,19,140,63,cream,16)+rect(51,64,131,22,red)+rect(53,199,127,32,gold)+line('M76 102V177M76 41H116')+
    put(sheet,78,94,.37)
 const tea=rot(rect(139,11,26,89,red),16)+line('M47 81H209L187 226H68Z','#f8c285')+
    rect(34,63,188,34,cream,14)+line('M79 115L84 153')+
    [[94,200],[132,193],[165,207],[107,164],[165,159]].map(([x,y])=>circ(x,y,12,brown)).join('')+star(153,124,.61)
 const rush=rot(rect(100,18,56,50,gold)+rect(78,18,100,33,cream)+
    line('M92 55H164L196 99V208Q196 234 170 234H86Q60 234 60 208V99Z',red)+
    circ(128,151,61,ink)+circ(128,151,48,cream)+line('M128 116V150L154 164')+put(light,124,133,.46),12)
 return {cards,potions:{instant_coffee:coffee,seat_thermos:thermos,milk_tea:tea,deadline_drink:rush}}
}
