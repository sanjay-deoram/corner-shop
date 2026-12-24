console.log(`
Corner Shop commands

  Run the shop      npm run db              start PostgreSQL in Docker
                    npm run db:reset        empty it (test runs leave products behind)
                    npm run dev:api         API on http://localhost:5080
                    npm run dev:web         website on http://localhost:4200

  Test              npm test                unit + web + integration
                    npm run test:unit       business rules (C#)          about 1 second
                    npm run test:web        Angular components           a few seconds
                    npm run test:integration  API + real database        needs Docker
                    npm run test:e2e        whole shop in a browser      starts the shop for you
                    npm run test:smoke      is the shop up?              set E2E_BASE_URL for a deployed one
                    npm run test:mutation   how good are the unit tests?

  Before you push   npm run lint            the same checks CI runs
                    npm run format          fix formatting
                    npm run contract:update after an intended API change

  Practise          npm run bug list        see exercises/README.md
`);
