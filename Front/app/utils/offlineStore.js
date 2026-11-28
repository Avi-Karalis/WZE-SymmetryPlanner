const DATABASE_NAME = 'wze-symmetry-planner'
const DATABASE_VERSION = 1
const LIST_STORE = 'forceLists'
const CATALOG_STORE = 'catalog'

function openDatabase() {
    if (!import.meta.client) throw new Error('Offline storage is only available in the browser.')

    return new Promise((resolve, reject) => {
        const request = indexedDB.open(DATABASE_NAME, DATABASE_VERSION)
        request.onupgradeneeded = () => {
            const database = request.result
            if (!database.objectStoreNames.contains(LIST_STORE))
                database.createObjectStore(LIST_STORE, { keyPath: 'storageKey' })
            if (!database.objectStoreNames.contains(CATALOG_STORE))
                database.createObjectStore(CATALOG_STORE, { keyPath: 'storageKey' })
        }
        request.onsuccess = () => resolve(request.result)
        request.onerror = () => reject(request.error)
    })
}

async function requestFromStore(storeName, mode, action) {
    const database = await openDatabase()
    return new Promise((resolve, reject) => {
        const transaction = database.transaction(storeName, mode)
        const request = action(transaction.objectStore(storeName))
        request.onsuccess = () => resolve(request.result)
        request.onerror = () => reject(request.error)
        transaction.oncomplete = () => database.close()
        transaction.onerror = () => reject(transaction.error)
    })
}

export function getOfflineLists(userId) {
    return requestFromStore(LIST_STORE, 'readonly', store => store.getAll())
        .then(records => records.filter(record => record.userId === userId))
}

export function getOfflineList(userId, id) {
    return requestFromStore(LIST_STORE, 'readonly', store => store.get(`${userId}:${id}`))
}

export function saveOfflineList(userId, list) {
    return requestFromStore(LIST_STORE, 'readwrite', store =>
        store.put({ ...list, userId, storageKey: `${userId}:${list.id}` }))
}

export async function updateOfflineList(userId, id, update) {
    const database = await openDatabase()
    return new Promise((resolve, reject) => {
        const transaction = database.transaction(LIST_STORE, 'readwrite')
        const store = transaction.objectStore(LIST_STORE)
        const request = store.get(`${userId}:${id}`)
        let updatedList = null

        request.onsuccess = () => {
            updatedList = request.result ?? null
            if (updatedList) {
                update(updatedList)
                store.put(updatedList)
            }
        }
        transaction.oncomplete = () => {
            database.close()
            resolve(updatedList)
        }
        transaction.onerror = () => {
            database.close()
            reject(transaction.error)
        }
        transaction.onabort = () => {
            database.close()
            reject(transaction.error)
        }
    })
}

export function deleteOfflineList(userId, id) {
    return requestFromStore(LIST_STORE, 'readwrite', store => store.delete(`${userId}:${id}`))
}

export function getOfflineCatalogValue(userId, key) {
    return requestFromStore(CATALOG_STORE, 'readonly', store => store.get(`${userId}:${key}`))
        .then(record => record?.value ?? null)
}

export function saveOfflineCatalogValue(userId, key, value) {
    return requestFromStore(CATALOG_STORE, 'readwrite', store =>
        store.put({ storageKey: `${userId}:${key}`, userId, value }))
}
