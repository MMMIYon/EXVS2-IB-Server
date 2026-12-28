import { http } from './http'
import type {
  PortalGroupView,
  PortalMailPage,
  PortalResult,
  PortalTagTeamView,
  PrivacyView,
  SavePrivacyRequest,
} from './types'

export const portalApi = {
  listMails(accessCode: string, chipId: string, page = 1, pageSize = 5) {
    const params = new URLSearchParams({
      page: String(page),
      pageSize: String(pageSize),
    })
    return http.get<PortalResult<PortalMailPage>>(
      `/ui/portal/mail/list/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}?${params.toString()}`,
    )
  },

  markMailRead(accessCode: string, chipId: string, mailId: number) {
    return http.post('/ui/portal/mail/read', { accessCode, chipId, mailId })
  },

  getExportEnabled() {
    return http.get<{ enabled?: boolean }>('/ui/portal/export/enabled')
  },

  getExportDownloadUrl(accessCode: string, chipId: string) {
    return `/ui/portal/export/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}`
  },

  getMyGroup(accessCode: string, chipId: string) {
    return http.get<PortalResult<PortalGroupView>>(
      `/ui/portal/group/mine/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}`,
    )
  },

  getPrivacy(accessCode: string, chipId: string) {
    return http.get<PortalResult<PrivacyView>>(
      `/ui/portal/settings/privacy/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}`,
    )
  },

  savePrivacy(payload: SavePrivacyRequest) {
    return http.post('/ui/portal/settings/privacy', payload)
  },

  saveStickerArchive(accessCode: string, chipId: string, kind: 'background' | 'effect', ids: number[]) {
    return http.post<PortalResult<Record<string, never>>>('/ui/portal/archive/sticker', {
      accessCode,
      chipId,
      kind,
      ids,
    })
  },

  listTagTeams(accessCode: string, chipId: string) {
    return http.get<PortalResult<PortalTagTeamView[]>>(
      `/ui/portal/team/list/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}`,
    )
  },
}
