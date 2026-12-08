import { spawnSync } from 'node:child_process'

const apiBase = process.env.NUXT_PUBLIC_MOBILE_API_BASE
    || 'https://wze-symmetryplanner.onrender.com/api'
const env = {
    ...process.env,
    NUXT_PUBLIC_API_BASE: apiBase,
}

function run(args) {
    const result = spawnSync(process.execPath, args, {
        env,
        stdio: 'inherit',
    })

    if (result.error) {
        console.error(result.error)
        process.exit(1)
    }

    if (result.status !== 0) process.exit(result.status ?? 1)
}

run(['node_modules/nuxt/bin/nuxt.mjs', 'generate'])
run(['node_modules/@capacitor/cli/bin/capacitor', 'sync'])
