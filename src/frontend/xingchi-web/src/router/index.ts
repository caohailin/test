import { createRouter, createWebHistory } from 'vue-router'
import DefaultLayout from '@/layouts/DefaultLayout.vue'
import DashboardView from '@/views/DashboardView.vue'

const router = createRouter({
  history: createWebHistory(),
  routes: [
    {
      path: '/',
      component: DefaultLayout,
      children: [
        { path: '', name: 'dashboard', component: DashboardView, meta: { title: '经营看板' } },
        // 投屏演示：独立路由，后端字段级白名单由 /present/{projectId} 接口保证（BR-6-11 / BR-6-13）
        { path: 'present/:projectId', name: 'present', component: DashboardView, meta: { title: '项目投屏', presentation: true } }
      ]
    }
  ]
})

export default router
