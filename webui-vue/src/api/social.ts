import { http } from './http'
import type {
  PortalGroupAssetsView,
  PortalGroupPage,
  PortalGroupView,
  PortalResult,
  PortalTagTeamView,
  PortalTokenView,
} from './types'

export interface GroupSavePayload {
  accessCode: string
  chipId: string
  groupName: string
  description: string
  emblemBaseId: number
  emblemPartsId: number
  emblemEffectId: number
  plateId: number
  recruiting: boolean
}

export const socialApi = {
  // Tag Team (Friend Partner)
  listTagTeams(accessCode: string, chipId: string) {
    return http.get<PortalResult<PortalTagTeamView[]>>(
      `/ui/portal/team/list/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}`,
    )
  },

  getTagTeamDetail(partnerCardId: number, accessCode: string, chipId: string) {
    return http.get<PortalResult<PortalTagTeamView>>(
      `/ui/portal/team/detail/${partnerCardId}/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}`,
    )
  },

  addTagTeamByToken(accessCode: string, chipId: string, token: string) {
    return http.post<PortalResult<unknown>>('/ui/portal/team/add-by-token', {
      accessCode,
      chipId,
      token,
    })
  },

  updateTagTeam(accessCode: string, chipId: string, partnerCardId: number, teamName: string, onlineTag: boolean) {
    return http.post<PortalResult<unknown>>('/ui/portal/team/update', {
      accessCode,
      chipId,
      partnerCardId,
      teamName,
      onlineTag,
    })
  },

  deleteTagTeam(accessCode: string, chipId: string, partnerCardId: number) {
    return http.post<PortalResult<unknown>>('/ui/portal/team/delete', {
      accessCode,
      chipId,
      partnerCardId,
    })
  },

  // Token
  createToken(accessCode: string, chipId: string, kind: 'partner' | 'group') {
    return http.post<PortalResult<PortalTokenView>>('/ui/portal/token/create', {
      accessCode,
      chipId,
      kind,
    })
  },

  // Group
  getMyGroup(accessCode: string, chipId: string) {
    return http.get<PortalResult<PortalGroupView>>(
      `/ui/portal/group/mine/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}`,
    )
  },

  getGroupDetail(groupId: number, accessCode: string, chipId: string) {
    return http.get<PortalResult<PortalGroupView>>(
      `/ui/portal/group/${groupId}/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}`,
    )
  },

  listRecruitingGroups(accessCode: string, chipId: string, page = 1, pageSize = 20) {
    return http.get<PortalResult<PortalGroupPage>>(
      `/ui/portal/group/list/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}?page=${page}&pageSize=${pageSize}`,
    )
  },

  getGroupAssets() {
    return http.get<PortalResult<PortalGroupAssetsView>>('/ui/portal/group/assets')
  },

  createGroup(payload: GroupSavePayload) {
    return http.post<PortalResult<PortalGroupView>>('/ui/portal/group/create', payload)
  },

  updateGroup(payload: GroupSavePayload) {
    return http.post<PortalResult<unknown>>('/ui/portal/group/update', payload)
  },

  joinGroup(accessCode: string, chipId: string, options: { groupId?: number; token?: string }) {
    return http.post<PortalResult<unknown>>('/ui/portal/group/join', {
      accessCode,
      chipId,
      ...options,
    })
  },

  quitGroup(accessCode: string, chipId: string) {
    return http.post<PortalResult<unknown>>('/ui/portal/group/quit', {
      accessCode,
      chipId,
    })
  },

  updateGroupMemberTeamName(accessCode: string, chipId: string, targetCardId: number, teamName: string) {
    return http.post<PortalResult<unknown>>('/ui/portal/group/member-team-name', {
      accessCode,
      chipId,
      targetCardId,
      teamName,
    })
  },

  transferGroupLeader(accessCode: string, chipId: string, targetCardId: number) {
    return http.post<PortalResult<unknown>>('/ui/portal/group/transfer', {
      accessCode,
      chipId,
      targetCardId,
    })
  },

  kickGroupMember(accessCode: string, chipId: string, targetCardId: number) {
    return http.post<PortalResult<unknown>>('/ui/portal/group/kick', {
      accessCode,
      chipId,
      targetCardId,
    })
  },
}
