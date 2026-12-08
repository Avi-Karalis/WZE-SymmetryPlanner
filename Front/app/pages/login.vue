<template>
    <div class="min-h-screen flex items-center justify-center bg-gray-100 dark:bg-gray-900">
        <div class="bg-white dark:bg-gray-800 rounded-2xl shadow-lg p-6 sm:p-10 flex flex-col items-center gap-5 w-full max-w-sm mx-4">
            <h1 class="text-2xl font-bold text-gray-800 dark:text-gray-100">WZE Symmetry Planner</h1>
            <p class="text-sm text-gray-500 dark:text-gray-400 text-center">{{ isRegistering ? 'Create an account to access your army lists' : 'Sign in to access your army lists' }}</p>

            <form class="w-full flex flex-col gap-3" @submit.prevent="submitPasswordForm">
                <input v-model="email" class="field-input" type="email" maxlength="254" autocomplete="email" placeholder="Email" required />
                <input
                    v-model="password"
                    class="field-input"
                    type="password"
                    :autocomplete="isRegistering ? 'new-password' : 'current-password'"
                    :minlength="isRegistering ? 12 : undefined"
                    maxlength="256"
                    placeholder="Password"
                    required
                />
                <p v-if="isRegistering" class="text-xs text-gray-500 dark:text-gray-400">Use at least 12 characters.</p>
                <button class="btn-primary w-full" type="submit" :disabled="submitting">
                    {{ submitting ? 'Please wait...' : isRegistering ? 'Create account' : 'Sign in with email' }}
                </button>
            </form>

            <button type="button" class="text-sm text-blue-600 dark:text-blue-400 hover:underline" @click="toggleRegistration">
                {{ isRegistering ? 'Already have an account? Sign in' : 'New here? Create an account' }}
            </button>

            <div class="w-full flex items-center gap-3 text-xs text-gray-400">
                <span class="h-px flex-1 bg-gray-300 dark:bg-gray-600"></span>
                <span>OR</span>
                <span class="h-px flex-1 bg-gray-300 dark:bg-gray-600"></span>
            </div>

            <div id="google-signin-btn"></div>

            <div v-if="offlineAvailable" class="w-full flex flex-col gap-2">
                <div class="h-px bg-gray-300 dark:bg-gray-600"></div>
                <button class="btn-primary w-full" type="button" :disabled="unlocking" @click="unlockCachedSession">
                    {{ unlocking ? 'Waiting for device authentication...' : 'Unlock cached lists offline' }}
                </button>
                <p class="text-xs text-gray-500 dark:text-gray-400 text-center">
                    Device authentication unlocks only lists saved on this device. Online sign-in is required to sync.
                </p>
            </div>

            <p v-if="error" class="text-red-500 text-sm text-center">{{ error }}</p>
        </div>
    </div>
</template>

<script setup>
definePageMeta({ middleware: [], layout: false })

const config = useRuntimeConfig()
const error = ref(null)
const email = ref('')
const password = ref('')
const isRegistering = ref(false)
const submitting = ref(false)
const unlocking = ref(false)
const { login, loginWithPassword, register, unlockOffline, offlineAvailable } = useAuth()
const router = useRouter()

onMounted(() => {
    // Dynamically load Google Identity Services script
    if (document.getElementById('google-gsi-script')) {
        initGoogleSignIn()
        return
    }
    const script = document.createElement('script')
    script.id = 'google-gsi-script'
    script.src = 'https://accounts.google.com/gsi/client'
    script.async = true
    script.defer = true
    script.onload = initGoogleSignIn
    document.head.appendChild(script)
})

function initGoogleSignIn() {
    window.google.accounts.id.initialize({
        client_id: config.public.googleClientId,
        callback: handleCredentialResponse,
    })
    window.google.accounts.id.renderButton(
        document.getElementById('google-signin-btn'),
        { theme: 'outline', size: 'large', text: 'continue_with', width: 280 }
    )
}

function toggleRegistration() {
    isRegistering.value = !isRegistering.value
    error.value = null
}

function getErrorMessage(error) {
    const data = error?.response?.data
    if (typeof data === 'string' && data.trim()) return data.slice(0, 300)
    if (data?.message || data?.detail || data?.title) return data.message || data.detail || data.title
    if (data?.errors) {
        const messages = Object.values(data.errors).flat().filter(message => typeof message === 'string')
        if (messages.length) return messages.join(' ')
    }
    if (error?.response) return `Request failed (${error.response.status}). Check that the API is running and its database is up to date.`
    if (error?.request) return 'Could not reach the API. Check that the API is running and try again.'
    return 'Authentication failed. Please try again.'
}

async function submitPasswordForm() {
    error.value = null
    submitting.value = true
    try {
        if (isRegistering.value) await register(email.value, password.value)
        else await loginWithPassword(email.value, password.value)
        await router.push('/force-lists')
    } catch (e) {
        error.value = getErrorMessage(e)
    } finally {
        submitting.value = false
    }
}

async function handleCredentialResponse(response) {
    error.value = null
    try {
        await login(response.credential)
        await router.push('/force-lists')
    } catch (e) {
        error.value = getErrorMessage(e)
    }
}

async function unlockCachedSession() {
    error.value = null
    unlocking.value = true
    try {
        const offlineUser = await unlockOffline()
        if (!offlineUser) {
            error.value = 'No valid offline profile is available on this device. Sign in while online first.'
            return
        }
        await router.push('/force-lists')
    } catch {
        error.value = 'Device authentication was not completed.'
    } finally {
        unlocking.value = false
    }
}
</script>
