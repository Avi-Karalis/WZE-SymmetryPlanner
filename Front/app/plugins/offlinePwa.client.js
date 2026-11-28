export default defineNuxtPlugin(() => {
    if (import.meta.dev || !('serviceWorker' in navigator)) return

    window.addEventListener('load', () => {
        navigator.serviceWorker.register('/sw.js').catch(error => {
            console.error('Failed to register the offline app shell.', error)
        })
    }, { once: true })
})
