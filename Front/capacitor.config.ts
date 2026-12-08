import type { CapacitorConfig } from '@capacitor/cli'

const config: CapacitorConfig = {
    appId: 'com.avikaralis.wzesymmetryplanner',
    appName: 'WZE Symmetry Planner',
    webDir: '.output/public',
    server: {
        androidScheme: 'https',
    },
}

export default config
