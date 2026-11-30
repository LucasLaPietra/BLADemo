import { defineConfig } from '@playwright/test';
import { resolve } from 'node:path';
import { mkdirSync } from 'node:fs';

const artifacts = resolve('../artifacts');
mkdirSync(artifacts, { recursive: true });
export default defineConfig({
  testDir: './e2e', fullyParallel: false, workers: 1, timeout: 30000,
  use: { baseURL: 'http://localhost:5085', channel: 'chrome', headless: true, trace: 'retain-on-failure' },
  webServer: {
    command: `dotnet run --project ../src/RecipeBook.Api --no-build --no-launch-profile -- --urls http://localhost:5085 --webroot "${resolve('dist/recipe-book/browser')}"`,
    url: 'http://localhost:5085/api/recipes', reuseExistingServer: false, timeout: 60000,
    env: { ASPNETCORE_ENVIRONMENT: 'Development', SeedDemo: 'true', ConnectionStrings__Recipes: `Data Source=${resolve(artifacts, `e2e-${Date.now()}.db`)}`, DOTNET_CLI_HOME: resolve(artifacts, 'dotnet') }
  }
});
