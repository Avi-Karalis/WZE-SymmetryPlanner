import { Capacitor } from '@capacitor/core'
import { BiometricAuth } from '@aparajita/capacitor-biometric-auth'
import { SecureStoragePlugin } from 'capacitor-secure-storage-plugin'

const PROFILE_KEY = 'wze.offline.profile'
const PENDING_LOGOUT_KEY = 'wze.offline.pending-logout'
const OFFLINE_SESSION_MAX_AGE_MS = 30 * 24 * 60 * 60 * 1000

export default defineNuxtPlugin({
    name: 'offline-unlock',
    enforce: 'pre',
    setup() {
        const isNative = Capacitor.isNativePlatform()

        async function readSavedProfile() {
            if (!isNative) return null

            try {
                const { value } = await SecureStoragePlugin.get({ key: PROFILE_KEY })
                const saved = JSON.parse(value)
                if (!saved?.user?.id || !Number.isFinite(saved.savedAt)) return null
                if (Date.now() - saved.savedAt > OFFLINE_SESSION_MAX_AGE_MS) {
                    await clear()
                    return null
                }
                return saved
            } catch {
                return null
            }
        }

        async function markLogoutPending() {
            if (isNative) {
                await SecureStoragePlugin.set({ key: PENDING_LOGOUT_KEY, value: 'true' })
            }
        }

        async function hasPendingLogout() {
            if (!isNative) return false
            try {
                const { value } = await SecureStoragePlugin.get({ key: PENDING_LOGOUT_KEY })
                return value === 'true'
            } catch {
                return false
            }
        }

        async function clearPendingLogout() {
            if (!isNative) return
            try {
                await SecureStoragePlugin.remove({ key: PENDING_LOGOUT_KEY })
            } catch {
                // No pending logout was stored.
            }
        }

        async function remember(user) {
            if (!isNative || !user?.id) return false

            const biometry = await BiometricAuth.checkBiometry()
            if (!biometry.deviceIsSecure) return false

            const offlineUser = {
                id: user.id,
                email: user.email,
                name: user.name,
                pictureUrl: user.pictureUrl,
            }
            await SecureStoragePlugin.set({
                key: PROFILE_KEY,
                value: JSON.stringify({ user: offlineUser, savedAt: Date.now() }),
            })
            return true
        }

        async function unlock() {
            const saved = await readSavedProfile()
            if (!saved) return null

            await BiometricAuth.authenticate({
                reason: 'Unlock your cached force lists',
                allowDeviceCredential: true,
                iosFallbackTitle: 'Use passcode',
                androidTitle: 'Unlock WZE Symmetry Planner',
                androidSubtitle: 'Authenticate to access cached data',
            })

            // Offline mode is limited to local force-list data. Never restore server roles.
            return {
                ...saved,
                user: { ...saved.user, role: 'User', hasPassword: false },
            }
        }

        async function hasSavedProfile() {
            return Boolean(await readSavedProfile())
        }

        async function clear() {
            if (!isNative) return
            try {
                await SecureStoragePlugin.remove({ key: PROFILE_KEY })
            } catch {
                // The profile may already have been removed or never created.
            }
        }

        return {
            provide: {
                offlineUnlock: {
                    isNative,
                    remember,
                    unlock,
                    hasSavedProfile,
                    clear,
                    markLogoutPending,
                    hasPendingLogout,
                    clearPendingLogout,
                },
            },
        }
    }
})
