<template>
    <div class="p-4 sm:p-6 max-w-4xl mx-auto">
        <PageHeader title="Force Lists">
            <div class="flex items-center gap-2">
                <button
                    class="btn-secondary"
                    :disabled="!isOnline || syncing || pendingCount === 0"
                    @click="syncPending"
                >
                    {{ syncing ? 'Syncing...' : `Sync now (${pendingCount})` }}
                </button>
                <NuxtLink to="/force-lists/create" class="btn-primary">+ New Force List</NuxtLink>
            </div>
        </PageHeader>

        <LoadingError :loading="loading" :error="error" />
        <p v-if="!isOnline" class="mb-4 rounded-lg border border-yellow-700 bg-yellow-900/30 p-3 text-sm text-yellow-200">
            Offline mode: lists and edits are saved in this browser and will sync when reconnected.
        </p>
        <p v-if="syncError" class="mb-4 rounded-lg border border-red-700 bg-red-900/30 p-3 text-sm text-red-200">
            {{ syncError }}
        </p>

        <div v-if="forceLists.length" class="grid gap-4">
            <div
                v-for="fl in forceLists"
                :key="fl.id"
                class="bg-gray-100 dark:bg-gray-800 border border-gray-300 dark:border-gray-700 rounded-lg p-4 flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3 hover:border-gray-400 dark:hover:border-gray-500 transition text-gray-800 dark:text-gray-100"
            >
                <div class="min-w-0">
                    <h2 class="text-lg font-semibold truncate">{{ fl.name }}</h2>
                    <div class="text-sm text-gray-400 mt-1 flex flex-wrap gap-3">
                        <span>Faction: <span class="text-gray-700 dark:text-gray-200">{{ fl.faction }}</span></span>
                        <span>Allegiance: <span class="text-gray-700 dark:text-gray-200">{{ fl.allegiance }}</span></span>
                        <span>Max DP: <span class="text-gray-700 dark:text-gray-200">{{ fl.maxDp }}</span></span>
                        <span>Units: <span class="text-gray-700 dark:text-gray-200">{{ fl.units?.length ?? 0 }}</span></span>
                        <span v-if="fl.syncStatus === 'pending'" class="text-yellow-500">Saved locally · Sync pending</span>
                        <span v-else-if="fl.syncStatus === 'conflict'" class="text-red-500">Sync conflict</span>
                    </div>
                </div>
                <div class="flex items-center gap-2 shrink-0">
                    <NuxtLink :to="`/force-lists/${fl.id}`" class="btn-primary text-sm">Open</NuxtLink>
                    <button class="btn-danger text-sm" @click="confirmDelete(fl)">Delete</button>
                </div>
            </div>
        </div>
        <p v-else-if="!loading" class="text-gray-400">No force lists yet. Create one to get started.</p>

        <ConfirmDelete v-if="deleteTarget" :name="deleteTarget.name" @confirm="doDelete" @cancel="deleteTarget = null" />
    </div>
</template>

<script setup>
import { ref, onMounted, onBeforeUnmount } from 'vue'

const { forceLists, loading, error, fetchAll, remove, syncError, pendingCount, syncing, syncPending } = useForceLists()
const deleteTarget = ref(null)
const isOnline = ref(true)

function updateOnlineStatus() {
    isOnline.value = navigator.onLine
}

onMounted(() => {
    updateOnlineStatus()
    window.addEventListener('online', updateOnlineStatus)
    window.addEventListener('offline', updateOnlineStatus)
    fetchAll()
})

onBeforeUnmount(() => {
    window.removeEventListener('online', updateOnlineStatus)
    window.removeEventListener('offline', updateOnlineStatus)
})

function confirmDelete(fl) {
    deleteTarget.value = fl
}

async function doDelete() {
    await remove(deleteTarget.value.id)
    deleteTarget.value = null
    await fetchAll()
}

definePageMeta({ layout: 'dark' })
</script>
