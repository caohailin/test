import axios from 'axios'

const request = axios.create({
  baseURL: '/api',
  timeout: 15000
})

export interface ApiResult<T> {
  success: boolean
  data?: T
  message?: string
  code?: string
}

export default request
