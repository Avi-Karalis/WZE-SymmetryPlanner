export default defineNuxtPlugin(async nuxtApp => {
    const { user, offlineMode, initializeSession } = useAuth()
    await initializeSession()

    const syncOfflineData = async () => {
        if (!navigator.onLine || !user.value || offlineMode.value) return
        await nuxtApp.runWithContext(() => {
            const lists = useForceLists()
            return Promise.allSettled([lists.syncPending(), lists.preloadCatalog()])
        })
    }

    const refreshOnlineSession = async () => {
        if (!navigator.onLine) return
        const onlineUser = await initializeSession()
        if (onlineUser && !offlineMode.value) await syncOfflineData()
    }

    window.addEventListener('online', () => void refreshOnlineSession())
    watch([user, offlineMode], ([currentUser, localOnly]) => {
        if (currentUser && !localOnly && navigator.onLine) void syncOfflineData()
    })
    nuxtApp.hook('app:mounted', () => {
        if (user.value && !offlineMode.value) void syncOfflineData()
    })
})
