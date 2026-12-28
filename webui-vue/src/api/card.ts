import { http } from './http'
import type {
  BareboneCardProfile,
  BasicProfile,
  BasicResponse,
  CardAuthorizationRequest,
  CardBattleSummary,
  FavouriteMs,
  PlayerLevelProfile,
} from './types'

export interface GameScreenshot {
  url: string
  savedAt: string
  fileName: string
}

export interface GameScreenshots {
  images: GameScreenshot[]
  canOpenFolder: boolean
}

export interface DeleteScreenshotRequest extends CardAuthorizationRequest {
  fileName: string
}

export const cardApi = {
  authorize(req: CardAuthorizationRequest) {
    return http.post<BasicResponse, CardAuthorizationRequest>('/ui/card/authorize', req)
  },

  deleteCard(req: CardAuthorizationRequest) {
    return http.post<BasicResponse, CardAuthorizationRequest>('/ui/card/delete', req)
  },

  listScreenshots(req: CardAuthorizationRequest) {
    return http.post<GameScreenshots, CardAuthorizationRequest>('/ui/screenshots/list', req)
  },

  openScreenshotFolder(req: CardAuthorizationRequest) {
    return http.post<void, CardAuthorizationRequest>('/ui/screenshots/open-folder', req)
  },

  deleteScreenshot(req: DeleteScreenshotRequest) {
    return http.post<BasicResponse, DeleteScreenshotRequest>('/ui/screenshots/delete', req)
  },

  getByAccessCode(accessCode: string, chipId: string) {
    return http.get<BareboneCardProfile>(
      `/ui/card/getBy/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}`,
    )
  },

  getBasicDisplayProfile(accessCode: string, chipId: string) {
    return http.get<BasicProfile>(
      `/ui/card/getBasicDisplayProfile/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}`,
    )
  },

  getPlayerLevelProfile(accessCode: string, chipId: string) {
    return http.get<PlayerLevelProfile>(
      `/ui/player-level/getPlayerLevelProfile/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}`,
    )
  },

  getBattleSummary(accessCode: string, chipId: string) {
    return http.get<CardBattleSummary>(
      `/ui/card/getBattleSummary/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}`,
    )
  },

  getAllFavouriteMs(accessCode: string, chipId: string) {
    return http.get<FavouriteMs[]>(
      `/ui/mobileSuit/getAllFavouriteMs/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}`,
    )
  },
}
