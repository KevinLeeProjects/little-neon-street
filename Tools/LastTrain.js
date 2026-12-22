// Last Train: a short original looping title theme. Run with node from the project directory.
const fs = require("fs"), sr=32000, beat=.8, len=64*beat*sr, a=new Float32Array(len), tau=Math.PI*2
let seed=8347
function rnd(){seed=(Math.imul(1664525,seed)+1013904223)>>>0;return seed/4294967296-.5}
function play(pos,midi,amp,decay,voice=0){
  const hz=440*Math.pow(2,(midi-69)/12),o=Math.round(pos*beat*sr)
  for(let i=0;i<sr*decay*6;i++){
    const t=i/sr,p=t*tau*hz, exp=Math.exp(-t/decay)
    let s=voice==1 ? Math.sin(p)+.36*Math.sin(p*2)*exp+.09*Math.sin(3*p)*exp :
        voice==2 ? Math.sin(p+1.2*Math.exp(-t*5)*Math.sin(p*2))+.13*Math.sin(p*3.003)*exp+.06*Math.sin(4.017*p)*exp :
        .65*Math.sin(p+.43*exp*Math.sin(p*2))+.35*Math.sin(p*1.002)+.14*exp*Math.sin(p*2)
    a[(o+i)%len]+=s*amp*exp*Math.min(1,t/(voice==2?.008:.034))
  }
}
const chords=[[38,53,57,60,64],[43,53,57,59,64],[36,52,55,59,62],[33,48,55,59,64],
 [41,52,57,60,67],[40,50,55,59,62],[38,53,57,60,64],[43,53,57,60,62],
 [38,53,57,60,64],[43,53,57,59,62],[40,52,55,59,62],[33,49,55,58,64],
 [38,53,57,60,65],[43,53,57,59,62],[36,52,55,59,64],[36,52,55,57,62]]
chords.forEach(([bass,...notes],b)=>{
 let t=b*4
 play(t,bass,.10,1.33,1)
 notes.forEach((n,j)=>play(t+.05*j,n,.043,1.18))
 if(b%4!=3)play(t+2.54,bass+12,.041,.5,1)
 play(t+2.6,notes[b%3],.032,.66)
})
const tune=[[.55,69],[1,72],[2.52,76],[3.5,72],[4,71],[5.55,69],[6,67],[8.05,64],[10.5,67],[11.55,71],[12,69],[15,67],[16,72],[17.55,76],[18,79],[20,76],[21,74],[23.55,71],[24,69],[25.55,67],[26,65],[28.54,64],[29,62]]
for (const [t,n] of tune) {
  play(t,n,.071,.65,2);play(t+.75,n,.012,.58,2)
  if(t<25){play(t+32,n+(t==2.52?3:t==12?3:t==23.55?1:0),.066,.74,2)}
}
play(58,65,.06,1,2);play(59.5,62,.05,.68,2);play(60,64,.069,1.2,2)
let wash=0
for(let i=0;i<len;i++){wash=.94*wash+.06*rnd();a[i]+=.046*wash+.003*rnd()}
let b=Buffer.alloc(44+len*2);b.write('RIFF');b.writeUInt32LE(b.length-8,4);b.write('WAVEfmt ',8)
b.writeUInt32LE(16,16);b.writeUInt16LE(1,20);b.writeUInt16LE(1,22);b.writeUInt32LE(sr,24)
b.writeUInt32LE(sr*2,28);b.writeUInt16LE(2,32);b.writeUInt16LE(16,34);b.write('data',36);b.writeUInt32LE(len*2,40)
for(let i=0;i<len;i++)b.writeInt16LE(Math.round(28600*Math.tanh(a[i]+.125*a[(i+len-8401)%len]+.088*a[(i+len-13333)%len])),44+2*i)
fs.writeFileSync('Assets/Resources/LastTrain.wav',b)