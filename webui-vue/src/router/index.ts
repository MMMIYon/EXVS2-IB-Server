import { createRouter, createWebHistory, type RouteRecordRaw } from 'vue-router'
import MainLayout from '@/layouts/MainLayout.vue'
import BasicInfoView from '@/views/BasicInfoView.vue'
import BattleRecordsView from '@/views/BattleRecordsView.vue'
import CustomizeMenuView from '@/views/CustomizeMenuView.vue'
import CustomizeSectionView from '@/views/CustomizeSectionView.vue'
import FriendProfileView from '@/views/FriendProfileView.vue'
import FriendRecruitView from '@/views/FriendRecruitView.vue'
import GoRedirectView from '@/views/GoRedirectView.vue'
import GroupCreateView from '@/views/GroupCreateView.vue'
import GroupCustomizeView from '@/views/GroupCustomizeView.vue'
import GroupDetailView from '@/views/GroupDetailView.vue'
import GroupJoinView from '@/views/GroupJoinView.vue'
import GroupMemberSettingView from '@/views/GroupMemberSettingView.vue'
import GroupMembersView from '@/views/GroupMembersView.vue'
import GroupQuitView from '@/views/GroupQuitView.vue'
import GroupTokenView from '@/views/GroupTokenView.vue'
import HomeView from '@/views/HomeView.vue'
import LoginView from '@/views/LoginView.vue'
import MailView from '@/views/MailView.vue'
import MobileSuitDetailView from '@/views/MobileSuitDetailView.vue'
import MobileSuitsView from '@/views/MobileSuitsView.vue'
import NewsDetailView from '@/views/NewsDetailView.vue'
import NewsListView from '@/views/NewsListView.vue'
import ProfileFriendsView from '@/views/ProfileFriendsView.vue'
import ProfileSettingsView from '@/views/ProfileSettingsView.vue'
import ProfileView from '@/views/ProfileView.vue'
import RankingBoardView from '@/views/RankingBoardView.vue'
import RankingMenuView from '@/views/RankingMenuView.vue'
import RecordBattleView from '@/views/RecordBattleView.vue'
import RecordsClassMatchView from '@/views/RecordsClassMatchView.vue'
import RecordsPracticeView from '@/views/RecordsPracticeView.vue'
import RecordsRouteView from '@/views/RecordsRouteView.vue'
import RecordsView from '@/views/RecordsView.vue'
import ScreenshotsView from '@/views/ScreenshotsView.vue'
import ServerPlayerLevelRanksView from '@/views/ServerPlayerLevelRanksView.vue'
import SocialView from '@/views/SocialView.vue'
import ViewCardHubView from '@/views/ViewCardHubView.vue'
import ViewCardMobileSuitView from '@/views/ViewCardMobileSuitView.vue'
import ViewCardSectionView from '@/views/ViewCardSectionView.vue'

const routes: RouteRecordRaw[] = [
  {
    path: '/',
    component: MainLayout,
    children: [
      { path: '', alias: '/index', name: 'home', component: HomeView },
      { path: 'SingularCardLogin', name: 'login', component: LoginView },
      { path: 'Go/:target', name: 'go', component: GoRedirectView },

      // Phase 2：新闻、站内信、账号资料/隐私/好友/导出、玩家设置与客制化菜单
      { path: 'news', name: 'news-list', component: NewsListView },
      { path: 'news/:id(\\d+)', name: 'news-detail', component: NewsDetailView },
      { path: 'Mail', name: 'mail', component: MailView },
      { path: 'Cards/Profile/:chipId', name: 'profile', component: ProfileView },
      { path: 'Cards/Profile/:chipId/settings', name: 'profile-settings', component: ProfileSettingsView },
      { path: 'Cards/Profile/:chipId/friends', name: 'profile-friends', component: ProfileFriendsView },
      { path: 'Cards/Customize/:chipId/basic', name: 'basic-info', component: BasicInfoView },
      { path: 'Cards/Customize/:chipId/customize', name: 'customize-menu', component: CustomizeMenuView },

      // Phase 3：战绩、对局记录/详情、练习/路线战绩、参战机体一览/详情、全部排行榜
      { path: 'Cards/ViewDetail/:chipId', name: 'records-hub', component: ViewCardHubView },
      { path: 'Cards/ViewDetail/:chipId/ms/:msId(\\d+)', name: 'records-ms-detail', component: ViewCardMobileSuitView },
      { path: 'Cards/ViewDetail/:chipId/:section', name: 'records-section', component: ViewCardSectionView },
      { path: 'Cards/BattleRecords/:chipId', name: 'battle-records', component: BattleRecordsView },
      { path: 'Records', name: 'records-days', component: RecordsView },
      { path: 'Records/Menu', redirect: '/Go/results' },
      { path: 'Records/ClassMatch', name: 'records-classmatch', component: RecordsClassMatchView },
      { path: 'Records/Battle/:id(\\d+)', name: 'record-battle', component: RecordBattleView },
      { path: 'Records/Practice', name: 'records-practice', component: RecordsPracticeView },
      { path: 'Records/Route', name: 'records-route', component: RecordsRouteView },
      { path: 'MobileSuits', name: 'mobile-suits', component: MobileSuitsView },
      { path: 'MobileSuits/:slug', name: 'mobile-suit-detail', component: MobileSuitDetailView },
      { path: 'Ranking', name: 'ranking-menu', component: RankingMenuView },
      { path: 'Ranking/:kind', name: 'ranking-board', component: RankingBoardView },
      { path: 'ServerPlayerLevelRanks', name: 'server-level-ranks', component: ServerPlayerLevelRanksView },
      { path: 'Screenshots', name: 'screenshots', component: ScreenshotsView },

      // Phase 4（角色设置 + 客制化）
      { path: 'Cards/Customize/:chipId/:section', name: 'customize-section', component: CustomizeSectionView },

      // Phase 5（好友与团队）
      { path: 'Social', name: 'social', component: SocialView },
      { path: 'Social/:initialTab', name: 'social-tab', component: SocialView },
      { path: 'Friend/Profile/:partnerCardId(\\d+)', name: 'friend-profile', component: FriendProfileView },
      { path: 'Friend/Recruit', name: 'friend-recruit', component: FriendRecruitView },
      { path: 'Group', redirect: '/Social' },
      { path: 'Group/Detail/:groupId(\\d+)', name: 'group-detail', component: GroupDetailView },
      { path: 'Group/Create', name: 'group-create', component: GroupCreateView },
      { path: 'Group/Join', name: 'group-join', component: GroupJoinView },
      { path: 'Group/Quit', name: 'group-quit', component: GroupQuitView },
      { path: 'Group/Token', name: 'group-token', component: GroupTokenView },
      { path: 'Group/Members', name: 'group-members', component: GroupMembersView },
      { path: 'Group/Member/Setting/:partnerCardId(\\d+)', name: 'group-member-setting', component: GroupMemberSettingView },
      { path: 'Group/Customize', name: 'group-customize', component: GroupCustomizeView },

      { path: ':pathMatch(.*)*', redirect: '/' },
    ],
  },
]

export const router = createRouter({
  history: createWebHistory('/'),
  routes,
  scrollBehavior: () => ({ top: 0 }),
})
