<template>
    <span
        v-if="status === 1"
        class="inline-flex items-center rounded-full border border-amber-500/50 bg-amber-100 px-2 py-0.5 text-[10px] font-bold uppercase tracking-wide text-amber-800 dark:bg-amber-900/40 dark:text-amber-300"
    >
        Testing
    </span>
</template>

<script setup>
defineProps({
    status: { type: Number, default: 0 },
})
</script>
