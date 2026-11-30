<template>
    <div class="p-4 sm:p-6 max-w-2xl mx-auto">
        <PageHeader title="Account" />

        <section class="bg-gray-100 dark:bg-gray-800 border border-gray-300 dark:border-gray-700 rounded-lg p-4 sm:p-6">
            <p class="text-sm text-gray-600 dark:text-gray-300 mb-5">Signed in as {{ user?.email }}</p>

            <div v-if="!user?.hasPassword" class="text-sm text-gray-600 dark:text-gray-300">
                This account uses Google sign-in and does not have a password to change.
            </div>

            <form v-else class="flex flex-col gap-3" @submit.prevent="submitPasswordChange">
                <h2 class="text-lg font-semibold">Change password</h2>
                <FormField label="Current password" :required="true">
                    <input v-model="currentPassword" class="field-input" type="password" maxlength="256" autocomplete="current-password" required />
                </FormField>
                <FormField label="New password" :required="true">
                    <input v-model="newPassword" class="field-input" type="password" maxlength="256" autocomplete="new-password" minlength="12" required />
                </FormField>
                <FormField label="Confirm new password" :required="true">
                    <input v-model="confirmPassword" class="field-input" type="password" maxlength="256" autocomplete="new-password" minlength="12" required />
                </FormField>
                <p class="text-xs text-gray-500 dark:text-gray-400">Use at least 12 characters.</p>
                <p v-if="error" class="text-sm text-red-500">{{ error }}</p>
                <p v-if="success" class="text-sm text-green-600 dark:text-green-400">Password changed successfully.</p>
                <div class="flex justify-end">
                    <button class="btn-primary" type="submit" :disabled="saving">
                        {{ saving ? 'Saving...' : 'Change password' }}
                    </button>
                </div>
            </form>
        </section>
    </div>
</template>

<script setup>
const { user, changePassword } = useAuth()
const currentPassword = ref('')
const newPassword = ref('')
const confirmPassword = ref('')
const error = ref(null)
const success = ref(false)
const saving = ref(false)

async function submitPasswordChange() {
    error.value = null
    success.value = false
    if (newPassword.value !== confirmPassword.value) {
        error.value = 'New passwords do not match.'
        return
    }

    saving.value = true
    try {
        await changePassword(currentPassword.value, newPassword.value)
        currentPassword.value = ''
        newPassword.value = ''
        confirmPassword.value = ''
        success.value = true
    } catch (e) {
        error.value = e?.response?.data?.message ?? 'Could not change password. Please try again.'
    } finally {
        saving.value = false
    }
}

definePageMeta({ layout: 'dark' })
</script>
