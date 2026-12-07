import request, { type ApiResult } from './request'

export interface FieldMetadata {
  key: string
  label: string
  control: string
  required: boolean
  readonly: boolean
  dictCode?: string | null
  rulesJson: string
  sortOrder: number
  isAudit: boolean
}

export interface ActionMetadata {
  key: string
  risk: number
}

export interface EntityMetadata {
  entityKey: string
  title: string
  description: string
  fields: FieldMetadata[]
  actions: ActionMetadata[]
}

/** 前端按声明渲染表单，不硬编码字段（BR-4-06 / BR-4-09）。 */
export async function getEntityMetadata(entityKey: string): Promise<EntityMetadata> {
  const { data } = await request.get<ApiResult<EntityMetadata>>(`/metadata/${entityKey}`)
  if (!data.success || !data.data) throw new Error(data.message ?? '获取元数据失败')
  return data.data
}
