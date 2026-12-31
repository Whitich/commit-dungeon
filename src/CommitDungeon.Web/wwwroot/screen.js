// Draws the 80x24 text screen of the game on a canvas.

const columns = 80;
const rows = 24;
const cells = columns * rows;
const font = 'ui-monospace, "Cascadia Mono", Consolas, Menlo, "DejaVu Sans Mono", monospace';

// Line characters are drawn by hand: fonts often leave gaps between them.
// Up, right, down, left.
const lines = { '│': [1, 0, 1, 0], '─': [0, 1, 0, 1], '┌': [0, 1, 1, 0], '┐': [0, 0, 1, 1], '└': [1, 1, 0, 0], '┘': [1, 0, 0, 1],
  '║': [1, 0, 1, 0], '═': [0, 1, 0, 1], '╔': [0, 1, 1, 0], '╗': [0, 0, 1, 1], '╚': [1, 1, 0, 0], '╝': [1, 0, 0, 1] };

let width = 10;
let height = 20;
let size = 16;

/** Whole pixels per cell, so that everything stays sharp. */
export function resizeScreen(canvas) {
  const scale = devicePixelRatio || 1;
  const available = Math.min(canvas.parentElement.clientWidth - 16, 1084, (innerHeight - 40) / 24 / 2 * 80);
  width = Math.max(4, Math.floor(Math.max(available, 300) * scale / columns));
  height = width * 2;
  canvas.width = width * columns;
  canvas.height = height * rows;
  canvas.style.width = canvas.width / scale + 'px';

  const context = canvas.getContext('2d');
  context.font = `100px ${font}`;
  size = Math.min(width * 100 / context.measureText('M').width, height * 0.86);
}

/** @param data all characters, then their styles as character codes: colour, plus 256 when bold */
export function drawScreen(canvas, data) {
  const context = canvas.getContext('2d');
  context.fillStyle = '#14161b';
  context.fillRect(0, 0, canvas.width, canvas.height);
  context.textBaseline = 'middle';

  let style = -1;
  for (let i = 0; i < cells; i++) {
    const character = data[i];
    if (character === ' ' || character === '\0') continue;
    const x = (i % columns) * width;
    const y = Math.floor(i / columns) * height;

    const wanted = data.charCodeAt(cells + i);
    if (wanted !== style) {
      style = wanted;
      context.fillStyle = color(style & 255);
      context.font = `${style > 255 ? 'bold ' : ''}${size}px ${font}`;
    }

    if (character === '█') context.fillRect(x, y + height * 0.1, width, height * 0.8);
    else if (character === '░') shade(context, x, y);
    else if (lines[character]) line(context, x, y, lines[character]);
    else context.fillText(character, x, y + height / 2);
  }
}

function shade(context, x, y) {
  const dot = Math.max(1, Math.round(width / 8));
  for (let row = 0; row < 4; row++)
    for (let column = 0; column < 2; column++)
      context.fillRect(x + (column + (row % 2) / 2 + 0.15) * width / 2, y + (row + 0.35) * height / 4, dot, dot);
}

function line(context, x, y, [up, right, down, left]) {
  const thick = Math.max(1, Math.round(width / 9));
  const cx = x + Math.floor((width - thick) / 2);
  const cy = y + Math.floor((height - thick) / 2);
  if (up) context.fillRect(cx, y, thick, cy - y + thick);
  if (down) context.fillRect(cx, cy, thick, y + height - cy);
  if (left) context.fillRect(x, cy, cx - x + thick, thick);
  if (right) context.fillRect(cx, cy, x + width - cx, thick);
}

/** The xterm 256 colour palette, from 16 up. */
function color(index) {
  if (index >= 232) {
    const gray = 8 + (index - 232) * 10;
    return `rgb(${gray} ${gray} ${gray})`;
  }
  const level = value => value === 0 ? 0 : 55 + value * 40;
  const cube = index - 16;
  return `rgb(${level(Math.floor(cube / 36))} ${level(Math.floor(cube / 6) % 6)} ${level(cube % 6)})`;
}
