import { loadRepository, parseSlug } from './github.js';
import { drawScreen, resizeScreen } from './screen.js';
import { playSounds, setMuted } from './sound.js';

const texts = {
  own: ['Turn a public GitHub repository into a dungeon:', 'Herkese açık bir GitHub reposunu zindana çevir:'],
  load: ['Open', 'Aç'],
  daily: ['Dungeon of the day', 'Günün zindanı'],
  demo: ['Demo', 'Demo'],
  share: ['Copy result', 'Sonucu kopyala'],
  soundOn: ['Sound: on', 'Ses: açık'],
  soundOff: ['Sound: off', 'Ses: kapalı'],
  source: ['Source code and terminal version', 'Kaynak kod ve terminal sürümü'],
  reading: ['Reading history...', 'Geçmiş okunuyor...'],
  ready: [
    'Commits are real. Diff sizes and monster types are estimated here; the terminal version reads the real ones.',
    'Commit\'ler gerçek. Diff boyutları ve canavar türleri burada tahmin edilir, terminal sürümü gerçeğini okur.',
  ],
  copied: ['Copied. Paste it anywhere!', 'Kopyalandı. İstediğin yere yapıştır!'],
  badSlug: ['Write it like this: owner/repo', 'Şöyle yaz: sahip/repo'],
  notFound: ['No public repository with this name.', 'Bu adla herkese açık bir repo yok.'],
  empty: ['This repository has no commits yet.', 'Bu repoda henüz commit yok.'],
  limit: [
    'GitHub allows only a few requests per hour without signing in. Try again later, or use the terminal version.',
    'GitHub giriş yapmadan saatte az sayıda isteğe izin veriyor. Sonra tekrar dene ya da terminal sürümünü kullan.',
  ],
  network: ['Could not reach GitHub.', 'GitHub\'a ulaşılamadı.'],
};

// Browser storage can be switched off; the game works without it.
globalThis.gameStore = {
  get(key) {
    try { return localStorage.getItem('commit-dungeon:' + key); } catch { return null; }
  },
  set(key, value) {
    try { localStorage.setItem('commit-dungeon:' + key, value); } catch { /* not remembered, that is fine */ }
  },
};

const $ = id => document.getElementById(id);
const canvas = $('screen');
const keys = { ArrowUp: 1, ArrowRight: 2, ArrowDown: 3, ArrowLeft: 4, Enter: 5, Escape: 6 };

let game;
let timer;
let slug = null;
let note = null;
let muted = globalThis.gameStore.get('muted') === '1';
let shownLanguage = '';
let shownButtons = '';

const text = key => texts[key][game.Language() === 'tr' ? 1 : 0];

function say(key) {
  note = key;
  $('note').textContent = key ? text(key) : '';
}

function update() {
  clearTimeout(timer);
  drawScreen(canvas, game.Draw());

  const language = game.Language();
  if (language !== shownLanguage) {
    shownLanguage = language;
    document.documentElement.lang = language;
    for (const element of document.querySelectorAll('[data-text]')) element.textContent = text(element.dataset.text);
    $('sound').textContent = text(muted ? 'soundOff' : 'soundOn');
    say(note);
  }

  const buttons = game.Buttons();
  if (buttons !== shownButtons) {
    shownButtons = buttons;
    showPad(buttons);
    $('share').hidden = buttons !== 'end';
  }

  const delay = game.Delay();
  if (delay > 0) timer = setTimeout(() => { game.Tick(); playSounds(game.Sounds()); update(); }, delay);
}

function press(character, key = 0) {
  const before = game.Buttons();
  game.Press(character, key);
  // Switching language or opening help must not repeat the sounds of the last blow.
  if (before === 'play' && !'tT?'.includes(character || ' ')) playSounds(game.Sounds());
  update();
}

/** Buttons for touch screens: only what can be pressed right now. */
function showPad(buttons) {
  const arrows = [['↑', '', 1, '3 / span 2'], ['X', 'x', 0, 'span 2'], ['F', 'f', 0, 'span 2'],
    ['←', '', 4, '1 / span 2'], ['↓', '', 3, 'span 2'], ['→', '', 2, 'span 2'], ['↵', '', 5, 'span 2'],
    ['1 ☕', '1', 0, 'span 2'], ['2 🦆', '2', 0, 'span 2'], ['3', '3', 0, 'span 1'], ['4', '4', 0, 'span 1'], ['␣', ' ', 0, 'span 1'], ['?', '?', 0, 'span 1']];
  const wide = (label, character, key = 0) => [label, character, key, 'span 2'];
  const sets = {
    play: arrows,
    title: [wide('↵', '', 5), wide('?', '?'), wide('TR / EN', 't')],
    heroes: ['1', '2', '3', '4'].map(c => wide(c, c)),
    two: ['1', '2'].map(c => wide(c, c)),
    three: ['1', '2', '3'].map(c => wide(c, c)),
    end: [wide('↻', 'r'), wide('TR / EN', 't')],
    enter: [wide('↵', '', 5)],
    confirm: [wide('✓', 'y'), wide('✕', 'n')],
  };
  $('pad').replaceChildren(...sets[buttons].map(([label, character, key, column]) => {
    const button = document.createElement('button');
    button.type = 'button';
    button.textContent = label;
    button.style.gridColumn = column;
    button.addEventListener('click', () => press(character, key));
    return button;
  }));
}

async function open(name) {
  const wanted = parseSlug(name);
  if (!wanted) return say('badSlug');
  say('reading');
  try {
    const repo = await loadRepository(wanted);
    if (!game.LoadLog(wanted, repo.total, repo.log)) return say('empty');
    slug = wanted;
    history.replaceState(null, '', '?repo=' + wanted);
    say('ready');
    $('repo').blur();
    update();
  } catch (error) {
    say(texts[error.message] ? error.message : 'network');
  }
}

function openBuiltIn(load) {
  load();
  slug = null;
  history.replaceState(null, '', location.pathname);
  say(null);
  document.activeElement?.blur();
  update();
}

function shareLink() {
  const link = new URL(location.pathname, location.href);
  if (slug) link.search = '?repo=' + slug;
  return link.href;
}

async function start() {
  const { dotnet } = await import('./_framework/dotnet.js');
  const runtime = await dotnet.create();
  const config = runtime.getConfig();
  await runtime.runMain(config.mainAssemblyName, []);
  game = (await runtime.getAssemblyExports(config.mainAssemblyName)).CommitDungeon.Web.Program;

  setMuted(muted);
  resizeScreen(canvas);
  $('loading').hidden = true;
  $('pad').hidden = false;
  $('repo-form').hidden = false;
  update();

  addEventListener('resize', () => { resizeScreen(canvas); update(); });
  addEventListener('keydown', event => {
    if (event.target instanceof HTMLInputElement || event.ctrlKey || event.metaKey || event.altKey) return;
    // Enter and space on a focused button belong to the button.
    if (event.target instanceof HTMLElement && event.target.closest('button, a') && (event.key === 'Enter' || event.key === ' ')) return;
    const key = keys[event.key] ?? 0;
    if (!key && event.key.length !== 1) return;
    event.preventDefault();
    press(key ? '' : event.key, key);
  });

  $('repo-form').addEventListener('submit', event => { event.preventDefault(); open($('repo').value); });
  $('daily').addEventListener('click', () => openBuiltIn(game.LoadDaily));
  $('demo').addEventListener('click', () => openBuiltIn(game.LoadDemo));
  $('sound').addEventListener('click', () => {
    muted = !muted;
    setMuted(muted);
    globalThis.gameStore.set('muted', muted ? '1' : '0');
    $('sound').textContent = text(muted ? 'soundOff' : 'soundOn');
    $('sound').blur();
  });
  $('share').addEventListener('click', async () => {
    const result = game.ShareText(shareLink());
    try {
      await navigator.clipboard.writeText(result);
      say('copied');
    } catch {
      prompt(text('share'), result);
    }
    $('share').blur();
  });

  const wanted = new URLSearchParams(location.search).get('repo');
  if (wanted) {
    $('repo').value = wanted;
    await open(wanted);
  }
}

start().catch(error => {
  console.error(error);
  $('loading').textContent = 'The game could not start in this browser.';
});
