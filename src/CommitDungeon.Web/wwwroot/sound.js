// Short beeps made on the spot, no sound files. One entry per EffectKind in Heroes.cs:
// [wave, start frequency, end frequency, seconds, volume]
const sounds = [
  ['square', 220, 150, 0.06, 0.05],    // hit
  ['square', 520, 180, 0.14, 0.07],    // critical
  ['sawtooth', 130, 60, 0.12, 0.07],   // hurt
  ['sine', 440, 880, 0.18, 0.08],      // heal
  ['triangle', 330, 660, 0.12, 0.10],  // kill
  ['sawtooth', 200, 30, 0.35, 0.10],   // blast
];

let context;
let muted = false;

export function setMuted(value) {
  muted = value;
}

/** @param kinds digits, see Program.Sounds */
export function playSounds(kinds) {
  if (muted || !kinds) return;
  try {
    context ??= new AudioContext();
    if (context.state === 'suspended') context.resume();
    for (const kind of kinds) play(sounds[kind]);
  } catch {
    muted = true; // No sound in this browser.
  }
}

function play([wave, from, to, seconds, volume]) {
  const now = context.currentTime;
  const oscillator = context.createOscillator();
  const gain = context.createGain();
  oscillator.type = wave;
  oscillator.frequency.setValueAtTime(from, now);
  oscillator.frequency.exponentialRampToValueAtTime(to, now + seconds);
  gain.gain.setValueAtTime(volume, now);
  gain.gain.exponentialRampToValueAtTime(0.0001, now + seconds);
  oscillator.connect(gain).connect(context.destination);
  oscillator.start(now);
  oscillator.stop(now + seconds);
}
