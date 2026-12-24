// Keeps three things in step: the running API, contracts/openapi.json and the TypeScript types Angular uses.
//   npm run contract:update   after an intended API change: rewrites both files, then commit them
//   npm run contract:check    in CI: fails if the TypeScript types are out of date
import { execFileSync } from 'node:child_process';
import { mkdtempSync, readFileSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';

const contract = resolve('contracts/openapi.json');
const types = resolve('src/web/src/app/api/schema.d.ts');
const run = (command, args, env = {}) =>
  execFileSync(command, args, { stdio: 'inherit', env: { ...process.env, ...env } });
const generateTypes = (output) =>
  run(process.execPath, ['node_modules/openapi-typescript/bin/cli.js', contract, '--output', output]);

const mode = process.argv[2];
if (mode === 'update') {
  run('dotnet', ['test', '--project', 'tests/Shop.IntegrationTests', '--filter-class', '*ContractTests'], {
    UPDATE_CONTRACT_PATH: contract,
  });
  generateTypes(types);
} else if (mode === 'check') {
  const folder = mkdtempSync(join(tmpdir(), 'contract-'));
  const fresh = join(folder, 'schema.d.ts');
  generateTypes(fresh);
  const same = readFileSync(fresh, 'utf8') === readFileSync(types, 'utf8');
  rmSync(folder, { recursive: true });
  if (!same) {
    console.error('\nTypeScript types are out of date. Run `npm run contract:update` and commit the result.');
    process.exit(1);
  }
  console.log('TypeScript types match the contract.');
} else {
  console.error('Usage: node scripts/contract.mjs update|check');
  process.exit(1);
}
