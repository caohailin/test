<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { api } from './api'
import MetaForm from './meta/MetaForm.vue'
import Dashboard from './views/Dashboard.vue'

const loggedIn = ref(!!localStorage.getItem('xc_token'))
const email = ref('admin@xc.com')
const password = ref('123456')
const entities = ref<Array<{ key: string; label: string }>>([])
const current = ref('Project')
const rows = ref<Record<string, unknown>[]>([])
const fields = ref<Array<Record<string, unknown>>>([])
const showForm = ref(false)
const editing = ref<Record<string, unknown> | null>(null)
const error = ref('')

async function login() {
  try {
    const r = await api.login(email.value, password.value)
    localStorage.setItem('xc_token', r.token)
    loggedIn.value = true
    await bootstrap()
  } catch (e) { error.value = (e as Error).message }
}

async function bootstrap() {
  entities.value = await api.metaEntities()
  await select(current.value)
}

async function select(key: string) {
  current.value = key
  const meta = await api.metaEntity(key)
  fields.value = meta.fields as Array<Record<string, unknown>>
  rows.value = await api.list(key)
  showForm.value = false
}

async function reload() { rows.value = await api.list(current.value) }

onMounted(() => { if (loggedIn.value) bootstrap().catch(e => error.value = e.message) })
</script>

<template>
  <div v-if="!loggedIn" class="login">
    <h2>星驰会展运营管理平台</h2>
    <input v-model="email" placeholder="账号" />
    <input v-model="password" type="password" placeholder="密码" />
    <button @click="login">登录</button>
    <p v-if="error" class="error">{{ error }}</p>
  </div>
  <div v-else class="layout">
    <aside>
      <h3>星驰会展</h3>
      <button class="link" @click="select('Project')">项目管理</button>
      <button class="link" @click="select('Contract')">销售合同</button>
      <button class="link" @click="select('Invoice')">开票收款</button>
      <button v-for="e in entities" :key="e.key" class="link" @click="select(e.key)">{{ e.label }}</button>
    </aside>
    <main>
      <Dashboard />
      <h2>{{ current }} 列表</h2>
      <button @click="editing = null; showForm = true">新增</button>
      <button @click="reload">刷新</button>
      <table>
        <thead><tr><th v-for="f in fields.slice(0, 6)" :key="String(f.key)">{{ f.label }}</th></tr></thead>
        <tbody>
          <tr v-for="(row, i) in rows" :key="i">
            <td v-for="f in fields.slice(0, 6)" :key="String(f.key)">{{ row[String(f.key)] ?? '-' }}</td>
          </tr>
        </tbody>
      </table>
    </main>
    <MetaForm v-if="showForm" :entity="current" :fields="fields" :record="editing"
              @close="showForm = false" @saved="reload" />
  </div>
</template>

<style scoped>
.login { max-width: 360px; margin: 15vh auto; display: grid; gap: 12px; }
.layout { display: flex; }
aside { width: 180px; background: #14213d; color: #fff; padding: 16px; }
.link { display: block; width: 100%; text-align: left; background: none; border: 0; color: #dbeafe; padding: 6px 0; }
main { flex: 1; padding: 20px; }
table { border-collapse: collapse; width: 100%; margin-top: 12px; }
td, th { border: 1px solid #ddd; padding: 6px; text-align: left; }
.error { color: #dc2626; }
</style>
