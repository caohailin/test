<template>
  <div>
    <h2>{{ title }}</h2>
    <el-alert type="info" :closable="false" title="基础工程已就绪：后端 API、元数据表单、数据权限、编号服务与数据库迁移已按开发边界规则落地。" />
    <el-row :gutter="16" style="margin-top: 16px">
      <el-col :span="8"><el-card>收入链</el-card></el-col>
      <el-col :span="8"><el-card>交付链</el-card></el-col>
      <el-col :span="8"><el-card>损益链</el-card></el-col>
    </el-row>
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import { useRoute } from 'vue-router'

const route = useRoute()
const title = computed(() => (route.meta.title as string) ?? '经营看板')
</script>
