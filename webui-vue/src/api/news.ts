import { http } from './http'
import type { NewsArticleDto } from './types'

export const newsApi = {
  list(page = 1, pageSize = 3, category?: string) {
    const params = new URLSearchParams({
      page: String(page),
      pageSize: String(pageSize),
    })
    if (category && category !== 'all') {
      params.set('category', category)
    }
    return http.get<NewsArticleDto[]>(`/ui/news/list?${params.toString()}`)
  },

  detail(id: number) {
    return http.get<NewsArticleDto>(`/ui/news/${id}`)
  },
}
