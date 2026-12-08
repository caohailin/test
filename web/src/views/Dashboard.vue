<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { api } from '../api'

const data = ref<Record<string, number>>({})
onMounted(() => api.dashboard().then(r => data.value = r).catch(() => {}))
</script>

<template>
  <section class="stats">
    <div><span>确认收入</span><strong>{{ data.recognized_revenue ?? 0 }}</strong></div>
    <div><span>归集成本</span><strong>{{ data.total_cost ?? 0 }}</strong></div>
    <div><span>项目毛利</span><strong>{{ data.profit ?? 0 }}</strong></div>
    <div><span>应收余额</span><strong>{{ data.receivable_balance ?? 0 }}</strong></div>
  </section>
</template>

<style scoped>
.stats { display: grid; grid-template-columns: repeat(4, 1fr); gap: 12px; margin-bottom: 20px; }
.stats div { background: #f8fafc; border: 1px solid #e2e8f0; padding: 12px; }
span { display: block; font-size: 12px; color: #64748b; }
strong { font-size: 20px; }
</style>
