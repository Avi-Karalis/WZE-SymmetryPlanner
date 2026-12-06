export default defineNuxtPlugin(async nuxtApp => {
    const { user, initializeSession } = useAuth()
    await initializeSession()
    const refreshOfflineData = () => nuxtApp.runWithContext(() => {
        const lists = useForceLists()
        return Promise.allSettled([lists.syncPending(), lists.preloadCatalog()])
    })

    window.addEventListener('online', refreshOfflineData)
    watch(user, currentUser => {
        if (currentUser) refreshOfflineData()
    })
    nuxtApp.hook('app:mounted', refreshOfflineData)
})
