// Plants real bugs in the shop so you can practise finding them.
//   npm run bug list           what customers reported
//   npm run bug start 04       plant bug 04
//   npm run bug stop           remove the planted bug
//   npm run bug verify [04]    prove that the test suite catches every bug (or just this one)
import { execFileSync, spawnSync } from 'node:child_process';
import { existsSync, readFileSync, rmSync, writeFileSync } from 'node:fs';

const ACTIVE = 'exercises/.active';
const bugs = JSON.parse(readFileSync('exercises/bugs/bugs.json', 'utf8'));

const suites = {
  unit: () => ['dotnet', ['test', '--project', 'tests/Shop.UnitTests']],
  integration: (test) => [
    'dotnet',
    ['test', '--project', 'tests/Shop.IntegrationTests', '--filter-method', `*.${test}`],
  ],
  web: () => [
    process.execPath,
    [`${process.cwd()}/node_modules/@angular/cli/bin/ng.js`, 'test', '--watch=false'],
    'src/web',
  ],
  e2e: (test) => [
    process.execPath,
    [
      `${process.cwd()}/node_modules/@playwright/test/cli.js`,
      'test',
      '--project=chromium',
      '--reporter=list',
      '--grep',
      test,
    ],
    'tests/e2e',
  ],
};

const patchFile = (bug) => `exercises/bugs/${bug.id}.patch`;
const plant = (bug) => execFileSync('git', ['apply', '-p1', patchFile(bug)], { stdio: 'inherit' });
const remove = (bug) =>
  execFileSync('git', ['apply', '-p1', '--reverse', patchFile(bug)], { stdio: 'inherit' });

function find(number) {
  const bug = number && bugs.find((b) => b.id.startsWith(number.padStart(2, '0')));
  if (!bug) fail(`No bug "${number ?? ''}". Run: npm run bug list`);
  return bug;
}

function fail(message) {
  console.error(message);
  process.exit(1);
}

function runSuite({ suite, test }) {
  const [command, args, cwd = '.'] = suites[suite](test);
  const result = spawnSync(command, args, { cwd, encoding: 'utf8', maxBuffer: 1e8 });
  return { passed: result.status === 0, output: `${result.stdout}${result.stderr}` };
}

const [action, number] = process.argv.slice(2);
const active = existsSync(ACTIVE) ? find(readFileSync(ACTIVE, 'utf8')) : undefined;
if (active && action !== 'stop' && action !== 'list')
  fail(`Bug ${active.id.slice(0, 2)} is still planted. Run: npm run bug stop`);

switch (action) {
  case 'list':
    for (const bug of bugs) console.log(`${bug.id.slice(0, 2)}  ${bug.report}`);
    break;

  case 'start': {
    const bug = find(number);
    plant(bug);
    writeFileSync(ACTIVE, bug.id);
    console.log(
      `Planted. The report says:\n\n  "${bug.report}"\n\nReproduce it, find it, then run: npm run bug stop`,
    );
    break;
  }

  case 'stop':
    if (!active) fail('No bug is planted.');
    remove(active);
    rmSync(ACTIVE);
    console.log(`Removed bug ${active.id}. The explanation is in exercises/answers.md.`);
    break;

  case 'verify': {
    let missed = 0;
    for (const bug of number ? [find(number)] : bugs) {
      plant(bug);
      let result;
      try {
        result = runSuite(bug.caughtBy);
      } finally {
        remove(bug);
      }
      // The run must fail because of the expected test. A failed build or a missing database proves nothing.
      const failedLines = result.output
        .split('\n')
        .filter((line) => /^\s*(failed |\S*FAIL|×|✘)/.test(line.replace(/\x1b\[[\d;]*m/g, '')));
      const caught = !result.passed && failedLines.some((line) => line.includes(bug.caughtBy.test));
      if (!caught) {
        missed++;
        console.log(result.output.split('\n').slice(-40).join('\n'));
      }
      console.log(
        `${caught ? 'caught' : 'MISSED'}  ${bug.id}  (${bug.caughtBy.suite}: ${bug.caughtBy.test})`,
      );
    }
    if (missed) fail(`\n${missed} bug(s) got past the tests.`);
    break;
  }

  default:
    fail('Usage: npm run bug list | start <number> | stop | verify [number]');
}
