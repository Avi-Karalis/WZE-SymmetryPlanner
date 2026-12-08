const sessionRefreshPromises = new WeakMap()

export function useAuth() {
    const nuxtApp = useNuxtApp()
    const router = useRouter()
    const user = useState('auth-user', () => null)
    const offlineMode = useState('auth-offline-mode', () => false)
    const offlineAvailable = useState('auth-offline-available', () => false)

    const isLoggedIn = computed(() => !!user.value)
    const isAdmin = computed(() => ['Admin', 'SuperAdmin'].includes(user.value?.role))
    const isSuperAdmin = computed(() => user.value?.role === 'SuperAdmin')
    const isPlaytester = computed(() => user.value?.role === 'Playtester')

    async function rememberOfflineProfile(profile) {
        try {
            offlineAvailable.value = await nuxtApp.$offlineUnlock.remember(profile)
        } catch (error) {
            offlineAvailable.value = false
            console.warn('Could not save an offline unlock profile.', error)
        }
    }

    function setOnlineUser(profile) {
        user.value = profile
        offlineMode.value = false
        void rememberOfflineProfile(profile)
        return profile
    }

    async function login(googleIdToken) {
        const { data } = await nuxtApp.$axios.post('/auth/google-login', { idToken: googleIdToken })
        return setOnlineUser(data)
    }

    async function loginWithPassword(email, password) {
        const { data } = await nuxtApp.$axios.post('/auth/password-login', { email, password })
        return setOnlineUser(data)
    }

    async function register(email, password) {
        const { data } = await nuxtApp.$axios.post('/auth/register', { email, password })
        return setOnlineUser(data)
    }

    async function changePassword(currentPassword, newPassword) {
        const { data } = await nuxtApp.$axios.post('/auth/change-password', { currentPassword, newPassword })
        return setOnlineUser(data)
    }

    function initializeSession() {
        let sessionRefreshPromise = sessionRefreshPromises.get(nuxtApp)
        if (!sessionRefreshPromise) {
            sessionRefreshPromise = (async () => {
                try {
                    if (await nuxtApp.$offlineUnlock.hasPendingLogout()) {
                        await nuxtApp.$axios.post('/auth/logout')
                        await nuxtApp.$offlineUnlock.clearPendingLogout()
                    }

                    const { data } = await nuxtApp.$axios.post('/auth/refresh')
                    setOnlineUser(data)
                    return data
                } catch (error) {
                    if (error.response?.status === 401) {
                        user.value = null
                        offlineMode.value = false
                        offlineAvailable.value = false
                        await nuxtApp.$offlineUnlock.clear()
                        return null
                    }

                    if (offlineMode.value && !error.response) return user.value

                    user.value = null
                    offlineMode.value = false
                    offlineAvailable.value = !error.response
                        && await nuxtApp.$offlineUnlock.hasSavedProfile()
                    return null
                } finally {
                    sessionRefreshPromises.delete(nuxtApp)
                }
            })()
            sessionRefreshPromises.set(nuxtApp, sessionRefreshPromise)
        }

        return sessionRefreshPromise
    }

    async function unlockOffline() {
        const saved = await nuxtApp.$offlineUnlock.unlock()
        if (!saved) return null

        user.value = saved.user
        offlineMode.value = true
        offlineAvailable.value = false
        return user.value
    }

    async function logout() {
        try {
            if (offlineMode.value) {
                await nuxtApp.$offlineUnlock.markLogoutPending()
            } else {
                try {
                    await nuxtApp.$axios.post('/auth/logout')
                    await nuxtApp.$offlineUnlock.clearPendingLogout()
                } catch (error) {
                    if (!error.response) await nuxtApp.$offlineUnlock.markLogoutPending()
                    else throw error
                }
            }
        } finally {
            await nuxtApp.$offlineUnlock.clear()
            user.value = null
            offlineMode.value = false
            offlineAvailable.value = false
            router.push('/login')
        }
    }

    return {
        user,
        isLoggedIn,
        isAdmin,
        isSuperAdmin,
        isPlaytester,
        offlineMode,
        offlineAvailable,
        login,
        loginWithPassword,
        register,
        changePassword,
        initializeSession,
        unlockOffline,
        logout,
    }
}
