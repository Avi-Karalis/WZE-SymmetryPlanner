<template>
    <div class="p-4 sm:p-6 max-w-7xl mx-auto">
        <PageHeader title="Units">
            <NuxtLink v-if="isAdmin" to="/units/create" class="btn-primary">+ New Unit</NuxtLink>
        </PageHeader>

        <LoadingError :loading="loading" :error="error" />

        <div class="mb-4">
            <input v-model="filterText" class="field-input w-full sm:max-w-xs" placeholder="Filter by name or faction..." />
        </div>

        <!-- Mobile card view -->
        <div v-if="filteredUnits.length" class="md:hidden flex flex-col gap-3">
            <div
                v-for="u in filteredUnits" :key="u.id"
                class="bg-gray-100 dark:bg-gray-800 border border-gray-300 dark:border-gray-700 rounded-lg p-3"
            >
                <div class="flex items-start justify-between gap-2 mb-2">
                    <div>
                        <NuxtLink :to="`/units/${u.id}`" class="text-blue-400 hover:underline font-semibold text-sm">{{ u.faction }} {{ u.unitType }}</NuxtLink>
                        <span v-if="(isAdmin || isPlaytester) && u.status === 1" class="ml-2 text-xs text-amber-600 dark:text-amber-400">Testing</span>
                        <div class="text-xs text-gray-500 dark:text-gray-400 mt-0.5">{{ u.designation?.join(', ') }}</div>
                    </div>
                    <div class="flex gap-1 shrink-0">
                        <button v-if="isAdmin" class="btn-sm btn-secondary" @click="startEdit(u)">Edit</button>
                        <button v-if="isAdmin" class="btn-sm btn-danger" @click="confirmDelete(u)">Del</button>
                    </div>
                </div>
                <div class="grid grid-cols-6 gap-1 text-center text-xs">
                    <div v-for="[label, val] in [['DP', u.dpCost],['MV',u.mv],['CC',u.cc],['ST',u.st],['DEF',u.def],['W',u.w]]" :key="label"
                        class="bg-gray-200 dark:bg-gray-700 rounded py-1">
                        <div class="text-gray-500 dark:text-gray-400">{{ label }}</div>
                        <div class="font-bold text-gray-800 dark:text-gray-100">{{ val }}</div>
                    </div>
                </div>
                <div v-if="u.weapons?.length" class="text-xs text-gray-500 dark:text-gray-400 mt-2 truncate">
                    {{ u.weapons.map(w => w.name).join(', ') }}
                </div>
            </div>
        </div>

        <!-- Desktop table -->
        <div v-if="filteredUnits.length" class="hidden md:block overflow-x-auto">
            <table class="w-full text-sm">
                <thead>
                    <tr class="bg-gray-200 dark:bg-gray-700 text-left text-gray-700 dark:text-gray-100">
                        <th class="px-3 py-2">Faction / Type</th>
                        <th class="px-3 py-2">Designation</th>
                        <th class="px-3 py-2 text-center">DP</th>
                        <th class="px-3 py-2 text-center">SP</th>
                        <th class="px-3 py-2 text-center">MV</th>
                        <th class="px-3 py-2 text-center">MW</th>
                        <th class="px-3 py-2 text-center">CC</th>
                        <th class="px-3 py-2 text-center">ST</th>
                        <th class="px-3 py-2 text-center">DEF</th>
                        <th class="px-3 py-2 text-center">AR</th>
                        <th class="px-3 py-2 text-center">W</th>
                        <th class="px-3 py-2 text-center">LD</th>
                        <th class="px-3 py-2">Weapons</th>
                        <th class="px-3 py-2 text-center">Actions</th>
                    </tr>
                </thead>
                <tbody>
                    <tr v-for="u in filteredUnits" :key="u.id" class="border-b border-gray-200 dark:border-gray-700 hover:bg-gray-100 dark:hover:bg-gray-800">
                        <td class="px-3 py-2">
                            <NuxtLink :to="`/units/${u.id}`" class="text-blue-400 hover:underline font-medium">{{ u.faction }} {{ u.unitType }}</NuxtLink>
                            <span v-if="(isAdmin || isPlaytester) && u.status === 1" class="ml-2 text-xs text-amber-600 dark:text-amber-400">Testing</span>
                        </td>
                        <td class="px-3 py-2 text-xs text-gray-600 dark:text-gray-300">{{ u.designation?.join(', ') }}</td>
                        <td class="px-3 py-2 text-center">{{ u.dpCost }}</td>
                        <td class="px-3 py-2 text-center">{{ u.spCost }}</td>
                        <td class="px-3 py-2 text-center">{{ u.mv }}</td>
                        <td class="px-3 py-2 text-center">{{ u.mw }}</td>
                        <td class="px-3 py-2 text-center">{{ u.cc }}</td>
                        <td class="px-3 py-2 text-center">{{ u.st }}</td>
                        <td class="px-3 py-2 text-center">{{ u.def }}</td>
                        <td class="px-3 py-2 text-center">{{ u.ar }}</td>
                        <td class="px-3 py-2 text-center">{{ u.w }}</td>
                        <td class="px-3 py-2 text-center">{{ u.ld }}</td>
                        <td class="px-3 py-2 text-xs text-gray-600 dark:text-gray-300">{{ u.weapons?.map(w => w.name).join(', ') || '—' }}</td>
                        <td class="px-3 py-2 text-center">
                            <RowActions v-if="isAdmin || isPlaytester" @edit="startEdit(u)" @delete="confirmDelete(u)" />
                        </td>
                    </tr>
                </tbody>
            </table>
        </div>
        <p v-else-if="!loading" class="text-gray-400">No units found.</p>

        <!-- Edit Modal -->
        <AppModal
            v-if="editTarget"
            title="Edit Unit"
            max-width="max-w-2xl"
            @close="closeModal"
        >
            <form @submit.prevent="saveUnit">
                <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
                    <FormField label="Faction" :required="true"><input v-model="form.faction" class="field-input" required /></FormField>
                    <FormField label="Unit Type" :required="true"><input v-model="form.unitType" class="field-input" required /></FormField>
                    <FormField label="Unit Status" :required="true">
                        <select v-model.number="form.status" class="field-input" required>
                            <option :value="0">Public</option>
                            <option :value="1">Playtest</option>
                        </select>
                    </FormField>
                    <FormField label="Designations (comma-separated)" :required="true" class="sm:col-span-2">
                        <input v-model="designationInput" class="field-input" placeholder="e.g. Trooper, Leader" required />
                    </FormField>
                    <FormField label="Designation Type Limit (comma-separated for multiple)">
                        <input v-model="form.designationTypeLimit" class="field-input" placeholder="e.g. Trooper  or  Undead Legionnaire, Necromutant" />
                    </FormField>
                    <FormField label="Designation Limit Value">
                        <input v-model.number="form.designationLimitValue" type="number" class="field-input" />
                    </FormField>
                    <FormField label="DP Cost" :required="true"><input v-model.number="form.dpCost" type="number" class="field-input" required /></FormField>
                    <FormField label="SP Cost"><input v-model.number="form.spCost" type="number" class="field-input" /></FormField>
                    <FormField label="MV"><input v-model.number="form.mv" type="number" class="field-input" /></FormField>
                    <FormField label="MW"><input v-model.number="form.mw" type="number" class="field-input" /></FormField>
                    <FormField label="CC"><input v-model.number="form.cc" type="number" class="field-input" /></FormField>
                    <FormField label="ST"><input v-model.number="form.st" type="number" class="field-input" /></FormField>
                    <FormField label="DEF"><input v-model.number="form.def" type="number" class="field-input" /></FormField>
                    <FormField label="AR"><input v-model.number="form.ar" type="number" class="field-input" /></FormField>
                    <FormField label="W"><input v-model.number="form.w" type="number" class="field-input" /></FormField>
                    <FormField label="PW"><input v-model.number="form.pw" type="number" class="field-input" /></FormField>
                    <FormField label="LD"><input v-model.number="form.ld" type="number" class="field-input" /></FormField>
                    <FormField label="Base"><input v-model.number="form.base" type="number" class="field-input" /></FormField>
                    <FormField label="Faction Availabilities (comma-separated)" class="sm:col-span-2">
                        <input v-model="factionAvailInput" class="field-input" placeholder="e.g. Capitol, Bauhaus" />
                    </FormField>
                    <FormField label="Weapons" class="sm:col-span-2">
                        <div class="border border-gray-300 dark:border-gray-600 rounded p-2 max-h-48 overflow-y-auto">
                            <label v-for="w in sortedWeapons" :key="w.id" class="flex items-center gap-2 py-1 cursor-pointer hover:bg-gray-100 dark:hover:bg-gray-700 px-1 rounded">
                                <input type="checkbox" :value="w.id" v-model="form.weaponIds" />
                                <span class="text-sm">{{ weaponLabel(w) }}</span>
                            </label>
                        </div>
                    </FormField>
                    <FormField label="Unit Special Abilities" class="sm:col-span-2">
                        <div class="border border-gray-300 dark:border-gray-600 rounded p-2 max-h-48 overflow-y-auto">
                            <label v-for="a in sortedAbilities" :key="a.id" class="flex items-center gap-2 py-1 cursor-pointer hover:bg-gray-100 dark:hover:bg-gray-700 px-1 rounded">
                                <input type="checkbox" :value="a.id" v-model="form.unitSpecialAbilityIds" />
                                <span class="text-sm">{{ abilityLabel(a) }}</span>
                            </label>
                        </div>
                    </FormField>
                </div>
                <div class="flex justify-end gap-3 mt-5">
                    <button type="button" class="btn-secondary" @click="closeModal">Cancel</button>
                    <button type="submit" class="btn-primary" :disabled="saving">{{ saving ? 'Saving...' : 'Save' }}</button>
                </div>
            </form>
        </AppModal>

        <!-- Delete Confirm -->
        <ConfirmDelete
            v-if="deleteTarget"
            :name="`${deleteTarget.faction} ${deleteTarget.unitType}`"
            @confirm="doDelete"
            @cancel="deleteTarget = null"
        />
    </div>
</template>

<script setup>
import { ref, computed, onMounted } from 'vue'

const { isAdmin, isPlaytester } = useAuth()
const { units, loading, error, fetchAll, create, update, remove } = useUnits()
const { weapons: allWeapons, fetchAll: fetchWeapons } = useWeapons()
const { abilities: allUnitAbilities, fetchAll: fetchUnitAbilities } = useUnitSpecialAbilities()

const filterText = ref('')
const editTarget = ref(null)
const deleteTarget = ref(null)
const saving = ref(false)
const designationInput = ref('')
const factionAvailInput = ref('')

const sortedWeapons = computed(() =>
    [...(allWeapons.value ?? [])].sort((a, b) => a.name.localeCompare(b.name))
)

const sortedAbilities = computed(() =>
    [...(allUnitAbilities.value ?? [])].sort((a, b) => {
        const nameCompare = a.name.localeCompare(b.name)
        if (nameCompare !== 0) return nameCompare
        return (a.valueX ?? '').toString().localeCompare((b.valueX ?? '').toString())
    })
)

function weaponLabel(w) {
    const sas = w.weaponSpecialAbilities?.map(s => s.name).join(', ')
    return sas ? `${w.name} (${sas})` : w.name
}

function abilityLabel(a) {
    const parts = [a.valueX, a.valueY].filter(Boolean).join(', ')
    return parts ? `${a.name} (${parts})` : a.name
}

const filteredUnits = computed(() => {
    const q = filterText.value.toLowerCase()
    return [...(units.value ?? [])]
        .filter(u => !q ||
            u.faction?.toLowerCase().includes(q) ||
            u.unitType?.toLowerCase().includes(q) ||
            u.designation?.some(d => d.toLowerCase().includes(q))
        )
        .sort((a, b) =>
            `${a.faction ?? ''} ${a.unitType ?? ''}`.localeCompare(`${b.faction ?? ''} ${b.unitType ?? ''}`, undefined, {
                sensitivity: 'base',
                numeric: true,
            }),
        )
})

const emptyForm = () => ({
    faction: '',
    unitType: '',
    status: 0,
    designation: [],
    designationTypeLimit: '',
    designationLimitValue: 0,
    dpCost: 0,
    spCost: 0,
    mv: 0, mw: 0, cc: 0, st: 0, def: 0, ar: 0, w: 1, pw: 0, ld: 0, base: 25,
    weaponIds: [],
    unitSpecialAbilityIds: [],
    factionAvailabilities: [],
})
const form = ref(emptyForm())

onMounted(async () => {
    await Promise.all([fetchAll(), fetchWeapons(), fetchUnitAbilities()])
})

function startEdit(u) {
    editTarget.value = u
    designationInput.value = u.designation?.join(', ') ?? ''
    factionAvailInput.value = u.factionAvailabilities?.join(', ') ?? ''
    form.value = {
        faction: u.faction,
        unitType: u.unitType,
        status: u.status ?? 0,
        designation: [...(u.designation ?? [])],
        designationTypeLimit: u.designationTypeLimit ?? '',
        designationLimitValue: u.designationLimitValue ?? 0,
        dpCost: u.dpCost, spCost: u.spCost,
        mv: u.mv, mw: u.mw, cc: u.cc, st: u.st, def: u.def,
        ar: u.ar, w: u.w, pw: u.pw, ld: u.ld, base: u.base,
        weaponIds: u.weapons?.map(w => w.id) ?? [],
        unitSpecialAbilityIds: u.unitSpecialAbilities?.map(a => a.id) ?? [],
        factionAvailabilities: [...(u.factionAvailabilities ?? [])],
    }
}

function closeModal() {
    editTarget.value = null
    designationInput.value = ''
    factionAvailInput.value = ''
    form.value = emptyForm()
}

async function saveUnit() {
    saving.value = true
    form.value.designation = designationInput.value.split(',').map(s => s.trim()).filter(Boolean)
    form.value.factionAvailabilities = factionAvailInput.value.split(',').map(s => s.trim()).filter(Boolean)
    try {
        await update(editTarget.value.id, form.value)
        await fetchAll()
        closeModal()
    } catch (e) {
        alert('Failed to save unit: ' + (e.response?.data || e.message))
    } finally {
        saving.value = false
    }
}

function confirmDelete(u) { deleteTarget.value = u }

async function doDelete() {
    try {
        await remove(deleteTarget.value.id)
        deleteTarget.value = null
    } catch (e) {
        alert('Failed to delete: ' + (e.response?.data || e.message))
    }
}

definePageMeta({ layout: 'dark' })
</script>
