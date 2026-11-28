// composables/useUnits.js
import { ref } from 'vue'
import { getOfflineCatalogValue, saveOfflineCatalogValue } from '../utils/offlineStore.js'

export function useUnits() {
  const { $axios } = useNuxtApp()
  const { user } = useAuth()
  const units = ref([])
  const loading = ref(false)
  const error = ref(null)

  async function cacheUnits(key, items) {
    const userId = user.value?.id
    if (!userId) return
    await saveOfflineCatalogValue(userId, key, items)
    const values = Array.isArray(items) ? items : [items]
    await Promise.all(values.filter(Boolean).map(unit => saveOfflineCatalogValue(userId, `unit:${unit.id}`, unit)))
  }

  async function fetchCatalog(key, endpoint) {
    const userId = user.value?.id
    if (!userId) return []
    if (navigator.onLine) {
      try {
        const response = await $axios.get(endpoint)
        await cacheUnits(key, response.data)
        return response.data
      } catch (err) {
        error.value = err
      }
    }
    return (await getOfflineCatalogValue(userId, key)) ?? []
  }

  const fetchAll = async () => {
    if (process.server) return
    loading.value = true
    error.value = null
    try {
      units.value = await fetchCatalog('units:all', '/Unit')
    } catch (err) {
      error.value = err
      console.error('Failed to fetch units', err)
    } finally {
      loading.value = false
    }
  }

  const fetchByFaction = async (faction) => {
    if (process.server) return []
    try {
      return await fetchCatalog(`units:faction:${faction}`, `/Unit/by-faction/${encodeURIComponent(faction)}`)
    } catch (err) {
      error.value = err
      console.error(`Failed to fetch units for faction ${faction}`, err)
      return []
    }
  }

  const fetchAllies = async (allegianceType) => {
    if (process.server) return []
    try {
      return await fetchCatalog(`units:allies:${allegianceType}`, `/Unit/allies/${allegianceType}`)
    } catch (err) {
      error.value = err
      console.error(`Failed to fetch allies for allegianceType ${allegianceType}`, err)
      return []
    }
  }

  const getById = async (id) => {
    if (process.server) return null
    loading.value = true
    try {
      return await fetchCatalog(`unit:${id}`, `/Unit/${id}`)
    } catch (err) {
      error.value = err
      console.error(`Failed to fetch unit ${id}`, err)
      return null
    } finally {
      loading.value = false
    }
  }

  const create = async (unit) => {
    if (process.server) return null
    loading.value = true
    try {
      const res = await $axios.post('/Unit', unit)
      units.value.push(res.data)
      return res.data
    } catch (err) {
      error.value = err
      throw err
    } finally {
      loading.value = false
    }
  }

  const remove = async (id) => {
    if (process.server) return
    try {
      await $axios.delete(`/Unit/${id}`)
      units.value = units.value.filter(u => u.id !== id)
    } catch (err) {
      error.value = err
      throw err
    }
  }

  const update = async (id, dto) => {
    if (process.server) return null
    try {
      const res = await $axios.put(`/Unit/${id}`, dto)
      const idx = units.value.findIndex(u => u.id === id)
      if (idx !== -1) units.value[idx] = res.data
      return res.data
    } catch (err) {
      error.value = err
      throw err
    }
  }

  return {
    units,
    loading,
    error,
    fetchAll,
    fetchByFaction,
    fetchAllies,
    create,
    getById,
    remove,
    update,
  }
}