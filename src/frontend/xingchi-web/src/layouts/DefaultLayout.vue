<template>
  <el-container class="layout">
    <el-aside width="220px" class="aside">
      <div class="brand">星驰会展运营管理平台</div>
      <el-menu :default-active="route.path" router background-color="#001529" text-color="#bfcbd9" active-text-color="#409eff">
        <el-menu-item index="/">
          <span>经营看板</span>
        </el-menu-item>
      </el-menu>
    </el-aside>
    <el-main class="main">
      <router-view />
    </el-main>
  </el-container>
</template>

<script setup lang="ts">
import { useRoute } from 'vue-router'
const route = useRoute()
</script>

<style scoped>
.layout { height: 100%; }
.aside { background: #001529; }
.brand { height: 60px; line-height: 60px; text-align: center; color: #fff; font-weight: 600; font-size: 15px; }
.main { background: #f5f7fa; padding: 20px; }
</style>
