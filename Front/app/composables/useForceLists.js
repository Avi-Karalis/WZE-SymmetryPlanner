import { ref, toRaw } from 'vue'
import {
    deleteOfflineList,
    getOfflineCatalogValue,
    getOfflineList,
    getOfflineLists,
    saveOfflineCatalogValue,
    saveOfflineList,
    updateOfflineList,
} from '../utils/offlineStore.js'

let activeSync = null

export function useForceLists() {
    const { $axios } = useNuxtApp()
    const { user } = useAuth()
    const forceLists = ref([])
    const loading = ref(false)
    const error = ref(null)
    const syncing = ref(false)
    const pendingCount = ref(0)
    const syncError = ref(null)

    const currentUserId = () => user.value?.id
    const isOnline = () => import.meta.client && navigator.onLine

    async function syncAfterCurrentRequest() {
        if (!isOnline()) return
        if (activeSync) await activeSync
        await syncPending()
    }

    async function refreshLocalLists() {
        const userId = currentUserId()
        if (!userId) return
        const lists = await getOfflineLists(userId)
        forceLists.value = lists.filter(list => !list.deleted)
        pendingCount.value = lists.filter(list => list.syncStatus === 'pending').length
    }

    async function fetchAll() {
        loading.value = true
        error.value = null
        try {
            const userId = currentUserId()
            if (!userId) {
                forceLists.value = []
                return
            }
            if (isOnline()) {
                try {
                    const response = await $axios.get('/force-lists')
                    const serverIds = new Set(response.data.map(list => list.id))
                    for (const serverList of response.data) {
                        const localList = await getOfflineList(userId, serverList.id)
                        if (localList?.syncStatus === 'pending' || localList?.syncStatus === 'conflict') continue
                        await saveOfflineList(userId, { ...serverList, serverExists: true, syncStatus: 'synced', deleted: false })
                    }
                    const cachedLists = await getOfflineLists(userId)
                    for (const cachedList of cachedLists) {
                        if (cachedList.syncStatus === 'synced' && !serverIds.has(cachedList.id))
                            await deleteOfflineList(userId, cachedList.id)
                    }
                } catch (err) {
                    console.warn('Using locally saved force lists because the API is unavailable.', err)
                }
            }
            await refreshLocalLists()
            if (isOnline()) await syncAfterCurrentRequest()
        } catch (err) {
            error.value = err
        } finally {
            loading.value = false
        }
    }

    async function getById(id) {
        const userId = currentUserId()
        if (!userId) return null
        const localList = await getOfflineList(userId, id)
        if (localList?.deleted) return null
        if (localList?.syncStatus === 'pending' || localList?.syncStatus === 'conflict' || !isOnline()) return localList
        try {
            const response = await $axios.get(`/force-lists/${id}`)
            const serverList = { ...response.data, serverExists: true, syncStatus: 'synced', deleted: false }
            await saveOfflineList(userId, serverList)
            return serverList
        } catch (err) {
            if (err.response?.status === 404 && localList?.syncStatus === 'synced') {
                await deleteOfflineList(userId, id)
                return null
            }
            return localList
        }
    }

    async function getCatalog(key, endpoint) {
        const userId = currentUserId()
        if (!userId) return []
        if (isOnline()) {
            try {
                const response = await $axios.get(endpoint)
                await saveOfflineCatalogValue(userId, key, response.data)
                const itemType = key.startsWith('faction-assets:') ? 'asset' : key.startsWith('faction-units:') ? 'unit' : null
                if (itemType) {
                    const items = Array.isArray(response.data) ? response.data : [response.data]
                    await Promise.all(items.filter(Boolean).map(item =>
                        saveOfflineCatalogValue(userId, `${itemType}:${item.id}`, item)))
                }
                return response.data
            } catch (err) {
                console.warn(`Using cached catalog data for ${key}.`, err)
            }
        }
        return (await getOfflineCatalogValue(userId, key)) ?? []
    }

    const getFactions = () => getCatalog('factions', '/force-lists/factions')
    const getUnitsForFaction = faction => getCatalog(`faction-units:${faction}`, `/force-lists/units/${encodeURIComponent(faction)}`)
    const getAssetsForFaction = faction => getCatalog(`faction-assets:${faction}`, `/force-lists/assets/${encodeURIComponent(faction)}`)

    async function preloadCatalog() {
        const userId = currentUserId()
        if (!isOnline() || !userId) return
        const factions = await getFactions()
        const requests = [
            ['/Unit', 'units:all', 'unit'],
            ['/Unit/allies/0', 'units:allies:0', 'unit'],
            ['/Unit/allies/1', 'units:allies:1', 'unit'],
        ]
        for (const faction of factions) {
            requests.push(
                [`/Unit/by-faction/${encodeURIComponent(faction)}`, `units:faction:${faction}`, 'unit'],
                [`/force-lists/assets/${encodeURIComponent(faction)}`, `faction-assets:${faction}`, 'asset'],
            )
        }
        await Promise.all(requests.map(async ([endpoint, key, itemType]) => {
            try {
                const response = await $axios.get(endpoint)
                const items = Array.isArray(response.data) ? response.data : [response.data]
                await saveOfflineCatalogValue(userId, key, response.data)
                await Promise.all(items.filter(Boolean).map(item =>
                    saveOfflineCatalogValue(userId, `${itemType}:${item.id}`, item)))
            } catch (err) {
                console.warn(`Could not preload catalog ${key}.`, err)
            }
        }))
    }

    async function create(dto) {
        loading.value = true
        error.value = null
        try {
            const userId = currentUserId()
            if (!userId) throw new Error('Sign in before creating a force list.')
            const id = crypto.randomUUID()
            await saveOfflineList(userId, {
                id,
                name: dto.name,
                faction: dto.faction,
                allegiance: Number(dto.allegiance) === 1 ? 'Servants of Darkness' : 'Agents of Light',
                allegianceType: Number(dto.allegiance),
                maxDp: dto.maxDp,
                maxSp: 0,
                currentDp: 0,
                currentSp: 0,
                userId,
                units: [],
                assets: [],
                revision: 0,
                mutationId: crypto.randomUUID(),
                syncStatus: 'pending',
                deleted: false,
            })
            await refreshLocalLists()
            if (isOnline()) await syncAfterCurrentRequest()
            return { forceListId: id }
        } catch (err) {
            error.value = err
            throw err
        } finally {
            loading.value = false
        }
    }

    async function syncOne(userId, list) {
        if (list.deleted) {
            if (list.serverExists ?? (list.revision > 0 || list.syncStatus === 'synced'))
                await $axios.delete(`/force-lists/${list.id}`)
            await deleteOfflineList(userId, list.id)
            return
        }
        const mutationId = list.mutationId || crypto.randomUUID()
        const response = await $axios.put(`/force-lists/${list.id}/sync`, {
            id: list.id,
            name: list.name,
            faction: list.faction,
            maxDp: list.maxDp,
            allegiance: list.allegianceType ?? (String(list.allegiance).toLowerCase().includes('darkness') ? 1 : 0),
            unitIds: (list.units ?? []).map(unit => unit.id),
            assetIds: (list.assets ?? []).map(asset => asset.id),
            expectedRevision: list.revision ?? 0,
            mutationId,
        })
        const current = await updateOfflineList(userId, list.id, current => {
            current.revision = response.data.revision
            current.serverExists = true
            if (!current.deleted && current.mutationId === mutationId) {
                current.syncStatus = 'synced'
                current.mutationId = null
            }
        })
        if (!current) return
        if (current.deleted) {
            await $axios.delete(`/force-lists/${current.id}`)
            await deleteOfflineList(userId, current.id)
            return
        }
    }

    async function syncPending() {
        const userId = currentUserId()
        if (!userId || !isOnline()) return
        if (activeSync) return activeSync
        activeSync = (async () => {
            syncing.value = true
            syncError.value = null
            try {
                const lists = await getOfflineLists(userId)
                for (const list of lists.filter(item => item.syncStatus === 'pending')) {
                    try {
                        await syncOne(userId, list)
                    } catch (err) {
                        const current = await getOfflineList(userId, list.id)
                        if (current && err.response?.status === 409) {
                            current.syncStatus = 'conflict'
                            current.syncError = err.response?.data?.message ?? 'This list changed on another device.'
                            await saveOfflineList(userId, current)
                        } else {
                            syncError.value = err.response?.data?.message ?? err.message ?? 'List sync failed.'
                        }
                    }
                }
                await refreshLocalLists()
            } finally {
                syncing.value = false
                activeSync = null
            }
        })()
        return activeSync
    }

    async function resolveConflict(id, resolution) {
        const userId = currentUserId()
        if (!userId || !isOnline()) throw new Error('Connect to resolve this synchronization conflict.')
        const localList = await getOfflineList(userId, id)
        if (!localList) return null
        const response = await $axios.get(`/force-lists/${id}`)
        if (resolution === 'server') {
            const serverList = { ...response.data, serverExists: true, syncStatus: 'synced', deleted: false }
            await saveOfflineList(userId, serverList)
            await refreshLocalLists()
            return serverList
        }
        localList.revision = response.data.revision
        localList.syncStatus = 'pending'
        localList.syncError = null
        localList.mutationId = crypto.randomUUID()
        await saveOfflineList(userId, localList)
        await syncPending()
        return getOfflineList(userId, id)
    }

    async function updateLocalList(id, update) {
        const userId = currentUserId()
        if (!userId) throw new Error('Sign in to edit force lists.')
        const list = await updateOfflineList(userId, id, list => {
            if (list.deleted) return
            update(list)
            list.syncStatus = 'pending'
            list.syncError = null
            list.mutationId = crypto.randomUUID()
        })
        if (!list || list.deleted) throw new Error('Force list not found.')
        await refreshLocalLists()
        if (isOnline()) await syncAfterCurrentRequest()
        return list
    }

    const updateMetadata = (id, metadata) => updateLocalList(id, list => {
        list.name = metadata.name.trim()
        list.maxDp = Number(metadata.maxDp)
        list.allegianceType = Number(metadata.allegiance)
        list.allegiance = list.allegianceType === 1 ? 'Servants of Darkness' : 'Agents of Light'
    })

    async function resolveCatalogItem(type, itemOrId) {
        if (typeof itemOrId === 'object' && itemOrId !== null) return structuredClone(toRaw(itemOrId))
        const userId = currentUserId()
        return userId ? getOfflineCatalogValue(userId, `${type}:${itemOrId}`) : null
    }

    async function remove(id) {
        const userId = currentUserId()
        const list = userId ? await getOfflineList(userId, id) : null
        if (!list) return
        const serverExists = list.serverExists ?? (list.revision > 0 || list.syncStatus === 'synced')
        if (!serverExists && !activeSync) await deleteOfflineList(userId, id)
        else {
            list.deleted = true
            list.serverExists = true
            list.syncStatus = 'pending'
            list.mutationId = crypto.randomUUID()
            await saveOfflineList(userId, list)
            if (isOnline()) await syncAfterCurrentRequest()
        }
        await refreshLocalLists()
    }

    async function addUnit(id, unitOrId) {
        const unit = await resolveCatalogItem('unit', unitOrId)
        if (!unit) throw new Error('Unit data is not cached. Connect once to load the catalog before building offline.')
        return updateLocalList(id, list => list.units.push(unit))
    }

    const removeUnit = (id, unitId) => updateLocalList(id, list => {
        const index = list.units.findIndex(unit => unit.id === unitId)
        if (index >= 0) list.units.splice(index, 1)
    })

    async function addAsset(id, assetOrId) {
        const asset = await resolveCatalogItem('asset', assetOrId)
        if (!asset) throw new Error('Asset data is not cached. Connect once to load the catalog before building offline.')
        return updateLocalList(id, list => list.assets.push(asset))
    }

    const removeAsset = (id, assetId) => updateLocalList(id, list => {
        const index = list.assets.findIndex(asset => asset.id === assetId)
        if (index >= 0) list.assets.splice(index, 1)
    })

    async function validate(forceListId) {
        if (!isOnline()) throw new Error('Online validation is unavailable while offline.')
        const userId = currentUserId()
        let localList = userId ? await getOfflineList(userId, forceListId) : null

        if (localList?.syncStatus === 'conflict')
            throw new Error(localList.syncError ?? 'Resolve the synchronization conflict before validating this force list.')

        if (localList?.syncStatus === 'pending') {
            await syncPending()
            localList = await getOfflineList(userId, forceListId)
            if (localList?.syncStatus !== 'synced')
                throw new Error(localList?.syncError ?? syncError.value ?? 'Force list changes could not be synchronized; validation was not run.')
        }

        const response = await $axios.post(`/force-lists/${forceListId}/validate`)
        return response.data
    }

    return {
        forceLists, loading, error, syncing, pendingCount, syncError,
        fetchAll, getById, getFactions, getUnitsForFaction, getAssetsForFaction,
        preloadCatalog, resolveConflict,
        create, remove, addUnit, removeUnit, validate, addAsset, removeAsset, syncPending, updateMetadata,
    }
}
