// Reads a public repository from the GitHub API with as few requests as possible:
// without signing in, GitHub allows 60 per hour.

const maxPages = 5;

const extensions = {
  'JavaScript': 'js', 'TypeScript': 'ts', 'Vue': 'vue', 'Svelte': 'svelte', 'C#': 'cs', 'Java': 'java', 'Kotlin': 'kt',
  'Swift': 'swift', 'Dart': 'dart', 'Scala': 'scala', 'F#': 'fs', 'Visual Basic .NET': 'vb', 'Python': 'py', 'Ruby': 'rb',
  'PHP': 'php', 'Lua': 'lua', 'Shell': 'sh', 'PowerShell': 'ps1', 'HTML': 'html', 'CSS': 'css', 'SCSS': 'scss', 'Less': 'less',
  'C': 'c', 'C++': 'cpp', 'Rust': 'rs', 'Go': 'go', 'Zig': 'zig', 'Assembly': 'asm', 'TSQL': 'sql', 'PLpgSQL': 'sql',
};

/** Accepts owner/repo and GitHub links. Returns owner/repo, or null. */
export function parseSlug(input) {
  const match = input.trim().replace(/^(https?:\/\/)?(www\.)?github\.com\//i, '')
    .match(/^([A-Za-z0-9-]{1,39})\/([A-Za-z0-9._-]{1,100}?)(\.git)?(\/.*)?$/);
  return match && !/^\.+$/.test(match[2]) ? `${match[1]}/${match[2]}` : null;
}

async function get(path) {
  let response;
  try {
    response = await fetch('https://api.github.com/repos/' + path, { headers: { Accept: 'application/vnd.github+json' } });
  } catch {
    throw new Error('network');
  }
  if (response.status === 404) throw new Error('notFound');
  if (response.status === 409) throw new Error('empty');
  if (response.status === 403 || response.status === 429) throw new Error('limit');
  if (!response.ok) throw new Error('network');
  return response;
}

/** Commits in the text format of CommitLog.cs, newest first. */
export async function loadRepository(slug) {
  const [first, languages] = await Promise.all([
    get(`${slug}/commits?per_page=100`),
    get(`${slug}/languages`).then(r => r.json()).catch(() => ({})),
  ]);
  const lastPage = Number(first.headers.get('Link')?.match(/[?&]page=(\d+)[^>]*>; rel="last"/)?.[1] ?? 1);

  // The newest page, the oldest page (the final boss lives there) and some in between.
  const count = Math.min(lastPage, maxPages);
  const pages = Array.from({ length: count - 1 }, (_, i) => 1 + Math.round((i + 1) * (lastPage - 1) / (count - 1)));
  const rest = await Promise.all(pages.map(p => get(`${slug}/commits?per_page=100&page=${p}`).then(r => r.json())));
  const all = [await first.json(), ...rest];

  const total = (lastPage - 1) * 100 + all.at(-1).length;
  return { total, log: all.flat().map(commit => toLog(commit, languages)).join('') };
}

function toLog({ sha, parents, commit }, languages) {
  const clean = value => String(value ?? '').split('\n')[0].replace(/[\x00-\x1f]/g, ' ');
  const fields = [sha, parents.map(p => p.sha).join(' '), clean(commit.author?.name), clean(commit.author?.date).slice(0, 10), clean(commit.message)];
  // The list has no diff sizes, and asking for each commit would use up the hourly limit.
  // So size and file type are guessed, always the same way for the same commit.
  const size = parents.length > 1 ? 0 : Math.round(10 ** (fraction(sha, 0) ** 1.5 * 4));
  return `\x1e${fields.join('\x1f')}\n${size}\t0\tfile.${extension(languages, fraction(sha, 8))}\n`;
}

/** A number from 0 to 1 out of 8 digits of the hash. */
const fraction = (sha, from) => parseInt(sha.slice(from, from + 8), 16) / 0xffffffff;

/** A language of the repository; the ones with more code come up more often. */
function extension(languages, at) {
  // Square roots, so that the smaller languages show up too. Every project has some docs and config.
  const weights = Object.entries(languages).filter(([name]) => extensions[name]).map(([name, size]) => [extensions[name], Math.sqrt(size)]);
  const code = weights.reduce((sum, [, weight]) => sum + weight, 0) || 1;
  weights.push(['json', code * 0.12], ['md', code * 0.06], ['other', code * 0.12]);
  let left = at * weights.reduce((sum, [, weight]) => sum + weight, 0);
  for (const [name, weight] of weights) if ((left -= weight) <= 0) return name;
  return 'other';
}
