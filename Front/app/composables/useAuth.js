export function useAuth() {
    const { $axios } = useNuxtApp()
    const router = useRouter()
    const user = useState('auth-user', () => null)

    const isLoggedIn = computed(() => !!user.value)
    const isAdmin = computed(() => ['Admin', 'SuperAdmin'].includes(user.value?.role))
    const isSuperAdmin = computed(() => user.value?.role === 'SuperAdmin')
    const isPlaytester = computed(() => user.value?.role === 'Playtester')
    async function login(googleIdToken) {
        const { data } = await $axios.post('/auth/google-login', { idToken: googleIdToken })
        user.value = data
        return data
    }

    async function loginWithPassword(email, password) {
        const { data } = await $axios.post('/auth/password-login', { email, password })
        user.value = data
        return data
    }

    async function register(email, password) {
        const { data } = await $axios.post('/auth/register', { email, password })
        user.value = data
        return data
    }

    async function changePassword(currentPassword, newPassword) {
        const { data } = await $axios.post('/auth/change-password', { currentPassword, newPassword })
        user.value = data
        return data
    }

    async function initializeSession() {
        try {
            const { data } = await $axios.post('/auth/refresh')
            user.value = data
        } catch {
            user.value = null
        }
    }

    async function logout() {
        try {
            await $axios.post('/auth/logout')
        } finally {
            user.value = null
            router.push('/login')
        }
    }

    return { user, isLoggedIn, isAdmin, isSuperAdmin, isPlaytester, login, loginWithPassword, register, changePassword, initializeSession, logout }
}
