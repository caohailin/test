<script setup lang="ts">
import { reactive } from 'vue'
import { api } from '../api'

const props = defineProps<{
  entity: string
  fields: Array<Record<string, unknown>>
  record: Record<string, unknown> | null
}>()
const emit = defineEmits(['close', 'saved'])
const form = reactive<Record<string, unknown>>({})

props.fields.forEach(f => {
  const key = String(f.key)
  if (!['id', 'created_by', 'created_at', 'status_code', 'version'].includes(key))
    form[key] = props.record?.[key] ?? ''
})

async function save() {
  const body: Record<string, unknown> = {}
  Object.entries(form).forEach(([k, v]) => { if (v !== '' && v !== null) body[k] = v })
  if (props.record?.id) await api.update(props.entity, String(props.record.id), body)
  else await api.create(props.entity, body)
  emit('saved')
  emit('close')
}
</script>

<template>
  <div class="mask" @click.self="emit('close')">
    <div class="dialog">
      <h3>编辑 {{ entity }}</h3>
      <label v-for="f in fields" :key="String(f.key)" v-show="form[String(f.key)] !== undefined">
        {{ f.label }}
        <select v-if="f.control === 'select'" v-model="form[String(f.key)]">
          <option value="">请选择</option>
        </select>
        <input v-else v-model="form[String(f.key)]" />
      </label>
      <div>
        <button @click="emit('close')">取消</button>
        <button class="primary" @click="save">保存</button>
      </div>
    </div>
  </div>
</template>

<style scoped>
.mask { position: fixed; inset: 0; background: rgba(0,0,0,.4); display: grid; place-items: center; }
.dialog { background: #fff; padding: 20px; width: 480px; }
label { display: block; margin: 8px 0; }
input, select { width: 100%; padding: 6px; box-sizing: border-box; }
.primary { background: #2563eb; color: #fff; }
</style>
