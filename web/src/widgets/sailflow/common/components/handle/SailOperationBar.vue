<template>
  <div class="sf-op-bar" :class="{ 'sf-op-bar--header': isHeader }">
    <div class="sf-op-bar__actions">
      <template v-if="canHandle && isParticipant">
        <el-button
          v-if="btnOn('Acknowledge') && isOuterBtn('Acknowledge')"
          :type="btnType('Acknowledge', 'primary')"
          :plain="btnPlain('Acknowledge')"
          :link="isTextBtn('Acknowledge')"
          :style="{ order: btnOrder('Acknowledge') }"
          :loading="loading"
          @click="ackVisible = true"
        >
          {{ btnLabel('Acknowledge') }}
        </el-button>
      </template>
      <template v-else-if="canHandle">
        <el-tag
          v-if="consultPending && isHeader"
          type="warning"
          size="small"
          effect="plain"
          class="sf-op-bar__consult-tag"
          :style="{ order: -1 }"
        >
          待沟通 {{ openParticipantCount }} 人
        </el-tag>
        <el-alert
          v-else-if="consultPending"
          type="warning"
          :closable="false"
          show-icon
          class="sf-op-bar__consult-alert"
          :style="{ order: -1 }"
          :title="`待沟通反馈（${openParticipantCount} 人），审批已锁定`"
        />
        <el-button
          v-if="showPrimarySubmit && !consultPending && isOuterBtn(primarySubmitId)"
          :type="btnType(primarySubmitId, 'success')"
          :plain="btnPlain(primarySubmitId)"
          :link="isTextBtn(primarySubmitId)"
          :style="{ order: btnOrder(primarySubmitId) }"
          :loading="loading"
          @click="approveVisible = true"
        >
          {{ approveActionLabel }}
        </el-button>
        <!-- 返送：紧挨通过（§G sort=15）；flex order=priority*1000+sort -->
        <el-button
          v-if="showResend && btnOn('Resend') && isOuterBtn('Resend')"
          :type="btnType('Resend', hasBackSrc ? 'primary' : '')"
          :plain="btnPlain('Resend')"
          :link="isTextBtn('Resend')"
          :style="{ order: btnOrder('Resend') }"
          :loading="loading"
          @click="onResend"
        >
          {{ resendActionLabel }}
        </el-button>
        <el-button
          v-if="showRejectOuter && !consultPending && isOuterBtn('Reject')"
          :type="btnType('Reject')"
          :plain="btnPlain('Reject')"
          :link="isTextBtn('Reject')"
          :style="{ order: btnOrder('Reject') }"
          :loading="loading"
          @click="rejectVisible = true"
        >
          {{ btnLabel('Reject') }}
        </el-button>
        <el-button
          v-if="btnOn('SendBack') && !consultPending && isOuterBtn('SendBack')"
          :plain="btnPlain('SendBack')"
          :link="isTextBtn('SendBack')"
          :type="btnType('SendBack', 'danger')"
          :style="{ order: btnOrder('SendBack') }"
          :loading="loading"
          :disabled="!previousNodes.length"
          @click="sendBackVisible = true"
        >
          {{ btnLabel('SendBack') }}
        </el-button>
        <el-button
          v-if="btnOn('SignForward') && !consultPending && isOuterBtn('SignForward')"
          :plain="btnPlain('SignForward')"
          :link="isTextBtn('SignForward')"
          :type="btnType('SignForward')"
          :style="{ order: btnOrder('SignForward') }"
          :loading="loading"
          @click="signVisible = true"
        >
          {{ btnLabel('SignForward') }}
        </el-button>
        <el-button
          v-if="btnOn('RemoveAssignee') && !consultPending && removableAssignees.length && isOuterBtn('RemoveAssignee')"
          :plain="btnPlain('RemoveAssignee')"
          :link="isTextBtn('RemoveAssignee')"
          :type="btnType('RemoveAssignee')"
          :style="{ order: btnOrder('RemoveAssignee') }"
          :loading="loading"
          @click="removeVisible = true"
        >
          {{ btnLabel('RemoveAssignee') }}
        </el-button>
        <el-button
          v-if="btnOn('ChangeAssignee') && !consultPending && isOuterBtn('ChangeAssignee')"
          :plain="btnPlain('ChangeAssignee')"
          :link="isTextBtn('ChangeAssignee')"
          :type="btnType('ChangeAssignee')"
          :style="{ order: btnOrder('ChangeAssignee') }"
          :loading="loading"
          @click="openChangeAssignee"
        >
          {{ btnLabel('ChangeAssignee') }}
        </el-button>
        <el-button
          v-if="btnOn('AddAssignee') && !consultPending && isOuterBtn('AddAssignee')"
          :plain="btnPlain('AddAssignee')"
          :link="isTextBtn('AddAssignee')"
          :type="btnType('AddAssignee')"
          :style="{ order: btnOrder('AddAssignee') }"
          :loading="loading"
          @click="openAddRole('AddAssignee')"
        >
          {{ btnLabel('AddAssignee') }}
        </el-button>
        <el-button
          v-if="btnOn('AddAssist') && !consultPending && isOuterBtn('AddAssist')"
          :plain="btnPlain('AddAssist')"
          :link="isTextBtn('AddAssist')"
          :type="btnType('AddAssist')"
          :style="{ order: btnOrder('AddAssist') }"
          :loading="loading"
          @click="openAddRole('AddAssist')"
        >
          {{ btnLabel('AddAssist') }}
        </el-button>
        <el-button
          v-if="btnOn('AddInform') && !consultPending && isOuterBtn('AddInform')"
          :plain="btnPlain('AddInform')"
          :link="isTextBtn('AddInform')"
          :type="btnType('AddInform')"
          :style="{ order: btnOrder('AddInform') }"
          :loading="loading"
          @click="openAddRole('AddInform')"
        >
          {{ btnLabel('AddInform') }}
        </el-button>
        <el-button
          v-if="btnOn('Urge') && !consultPending && isOuterBtn('Urge')"
          :plain="btnPlain('Urge')"
          :link="isTextBtn('Urge')"
          :type="btnType('Urge')"
          :style="{ order: btnOrder('Urge') }"
          :loading="loading"
          @click="openUrge"
        >
          {{ btnLabel('Urge') }}
        </el-button>
        <el-button
          v-if="btnOn('TakeOn') && !consultPending && isOuterBtn('TakeOn')"
          :plain="btnPlain('TakeOn')"
          :link="isTextBtn('TakeOn')"
          :type="btnType('TakeOn', 'primary')"
          :style="{ order: btnOrder('TakeOn') }"
          :loading="loading"
          @click="onTakeOn"
        >
          {{ btnLabel('TakeOn') }}
        </el-button>
        <!-- 批示区内直录，工具栏不再提供「写批示」弹窗入口 -->
        <el-button
          v-if="btnOn('Transfer') && !consultPending && isOuterBtn('Transfer')"
          :plain="btnPlain('Transfer')"
          :link="isTextBtn('Transfer')"
          :type="btnType('Transfer')"
          :style="{ order: btnOrder('Transfer') }"
          :loading="loading"
          @click="transferVisible = true"
        >
          {{ btnLabel('Transfer') }}
        </el-button>
        <el-button
          v-if="btnOn('Delegate') && !consultPending && isOuterBtn('Delegate')"
          :plain="btnPlain('Delegate')"
          :link="isTextBtn('Delegate')"
          :type="btnType('Delegate')"
          :style="{ order: btnOrder('Delegate') }"
          :loading="loading"
          @click="delegateVisible = true"
        >
          {{ btnLabel('Delegate') }}
        </el-button>
        <el-button
          v-if="btnOn('Consult') && isOuterBtn('Consult')"
          :plain="btnPlain('Consult')"
          :link="isTextBtn('Consult')"
          :type="btnType('Consult')"
          :style="{ order: btnOrder('Consult') }"
          :loading="loading"
          @click="consultVisible = true"
        >
          {{ btnLabel('Consult') }}
        </el-button>
        <el-button
          v-if="btnOn('RecallConsult') && consultPending && isOuterBtn('RecallConsult')"
          :plain="btnPlain('RecallConsult')"
          :link="isTextBtn('RecallConsult')"
          :type="btnType('RecallConsult', 'warning')"
          :style="{ order: btnOrder('RecallConsult') }"
          :loading="loading"
          @click="onRecallConsult"
        >
          {{ btnLabel('RecallConsult') }}
        </el-button>
        <el-button
          v-if="btnOn('Copyto') && isOuterBtn('Copyto')"
          :plain="btnPlain('Copyto')"
          :link="isTextBtn('Copyto')"
          :type="btnType('Copyto')"
          :style="{ order: btnOrder('Copyto') }"
          :loading="loading"
          @click="copytoVisible = true"
        >
          {{ btnLabel('Copyto') }}
        </el-button>
        <el-button
          v-if="btnOn('Revise') && !consultPending && isOuterBtn('Revise')"
          :plain="btnPlain('Revise')"
          :link="isTextBtn('Revise')"
          :type="btnType('Revise')"
          :style="{ order: btnOrder('Revise') }"
          :loading="loading"
          @click="onRevise"
        >
          {{ btnLabel('Revise') }}
        </el-button>
      </template>
      <el-button
        v-if="showJump && btnOn('Jump') && isOuterBtn('Jump')"
        :plain="btnPlain('Jump')"
          :link="isTextBtn('Jump')"
        :type="btnType('Jump')"
        :style="{ order: btnOrder('Jump') }"
        :loading="loading"
        @click="openJump"
      >
        {{ btnLabel('Jump') }}
      </el-button>
      <el-button
        v-if="showWithdraw && btnOn('Withdraw') && isOuterBtn('Withdraw')"
        :plain="btnPlain('Withdraw')"
          :link="isTextBtn('Withdraw')"
        :type="btnType('Withdraw')"
        :style="{ order: btnOrder('Withdraw') }"
        :loading="loading"
        @click="onWithdraw"
      >
        {{ btnLabel('Withdraw') }}
      </el-button>
      <el-button
        v-if="showClose && btnOn('Close') && isOuterBtn('Close')"
        :type="btnType('Close', 'warning')"
        :plain="btnPlain('Close')"
          :link="isTextBtn('Close')"
        :style="{ order: btnOrder('Close') }"
        :loading="loading"
        @click="onClose"
      >
        {{ btnLabel('Close') }}
      </el-button>
      <el-button
        v-if="showClose && btnOn('Terminate') && isOuterBtn('Terminate')"
        :type="btnType('Terminate', 'danger')"
        :plain="btnPlain('Terminate')"
          :link="isTextBtn('Terminate')"
        :style="{ order: btnOrder('Terminate') }"
        :loading="loading"
        @click="onTerminate"
      >
        {{ btnLabel('Terminate') }}
      </el-button>
      <el-button
        v-if="showClose && btnOn('Discard') && isOuterBtn('Discard')"
        :type="btnType('Discard', 'danger')"
        :plain="btnPlain('Discard')"
          :link="isTextBtn('Discard')"
        :style="{ order: btnOrder('Discard') }"
        :loading="loading"
        @click="onDiscard"
      >
        {{ btnLabel('Discard') }}
      </el-button>
      <el-button
        v-if="showClose && btnOn('Reverse') && isOuterBtn('Reverse')"
        :type="btnType('Reverse', 'warning')"
        :plain="btnPlain('Reverse')"
          :link="isTextBtn('Reverse')"
        :style="{ order: btnOrder('Reverse') }"
        :loading="loading"
        @click="onReverse"
      >
        {{ btnLabel('Reverse') }}
      </el-button>

      <el-button
        v-for="cb in outerCustomButtons"
        :key="'custom-' + cb.id"
        :type="(cb.theme as any) || 'primary'"
        :plain="btnPlain(cb.id)"
        :link="isTextBtn(cb.id)"
        :style="{ order: cb.sort ?? 50 }"
        @click="onCustomClick(cb)"
      >
        {{ cb.displayName || cb.id }}
      </el-button>

      <el-dropdown
        v-if="moreMenuItems.length"
        class="sf-op-bar__more"
        trigger="click"
        :style="{ order: moreMenuOrder }"
        @command="onMoreCommand"
      >
        <el-button plain>
          更多
          <el-icon class="el-icon--right"><ArrowDown /></el-icon>
        </el-button>
        <template #dropdown>
          <el-dropdown-menu>
            <el-dropdown-item v-for="it in moreMenuItems" :key="it.id" :command="it.id">
              {{ it.label }}
            </el-dropdown-item>
          </el-dropdown-menu>
        </template>
      </el-dropdown>
      <span v-if="isHeader" class="sf-op-bar__sep" aria-hidden="true" />
    </div>

    <!-- 阅办 -->
    <el-dialog
      v-model="ackVisible"
      :title="btnLabel('Acknowledge')"
      width="700px"
      align-center
      class="sf-op-verb-dialog"
      append-to-body
      destroy-on-close
      :close-on-click-modal="false"
      :close-on-press-escape="false"
    >
      <el-form label-position="top" @submit.prevent>
        <el-form-item label="阅办意见" required>
          <el-input
            v-model="ackComment"
            type="textarea"
            :rows="3"
            placeholder="请输入反馈意见"
          />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="ackVisible = false">取消</el-button>
        <el-button type="primary" :loading="loading" @click="onAcknowledge">
          {{ btnLabel('Acknowledge') }}
        </el-button>
      </template>
    </el-dialog>

    <!-- 通过 -->
    <el-dialog
      v-model="approveVisible"
      :title="approveActionLabel"
      width="700px"
      align-center
      class="sf-op-verb-dialog"
      append-to-body
      destroy-on-close
      :close-on-click-modal="false"
      :close-on-press-escape="false"
    >
      <el-form label-position="top" @submit.prevent>
        <el-form-item
          v-if="showAttitudePicker"
          :label="approveAttitudeRequire ? '批示态度（必选）' : '批示态度'"
          :required="approveAttitudeRequire"
        >
          <el-radio-group v-model="attitude">
            <el-radio
              v-for="a in attitudeOptions"
              :key="a.code"
              :value="a.code"
              :label="a.code"
            >
              {{ a.label }}
            </el-radio>
          </el-radio-group>
        </el-form-item>
        <el-form-item :label="approveCommentRequire ? '办理意见（必填）' : '办理意见'">
          <SailMentionTextarea
            v-model="comment"
            :rows="3"
            :placeholder="approveCommentRequire ? '请输入办理意见' : '请输入办理意见（可选）'"
          />
          <SailPhrasePicker
            kind="approve"
            tone="primary"
            @pick="v => (comment = appendPhrase(comment, v))"
          >
            <template #leading>
              <SailMentionAtPicker @pick="p => onSendMentionPick(p)" />
            </template>
          </SailPhrasePicker>
        </el-form-item>
        <el-form-item v-if="opinionAllowAttachment" label="批示附件">
          <div class="sf-op-write-opinion__files">
            <el-upload
              :show-file-list="false"
              :disabled="sendOpinionUploading"
              multiple
              :before-upload="onSendOpinionBeforeUpload"
            >
              <el-button :loading="sendOpinionUploading">上传附件</el-button>
            </el-upload>
            <div v-if="sendOpinionAttaches.length" class="sf-op-write-opinion__file-list">
              <el-tag
                v-for="(f, idx) in sendOpinionAttaches"
                :key="f.Url || idx"
                closable
                class="sf-op-write-opinion__file-tag"
                @close="sendOpinionAttaches.splice(idx, 1)"
              >
                {{ f.FileName || '附件' }}
              </el-tag>
            </div>
          </div>
        </el-form-item>
        <el-form-item v-if="opinionRequireAuth" label="身份验证" required>
          <el-input
            v-model="sendOpinionAuthPassword"
            type="password"
            show-password
            placeholder="请输入登录密码确认"
            autocomplete="current-password"
          />
        </el-form-item>
        <el-form-item v-if="signEnable" label="签名" required>
          <div class="sf-op-pop__sign">
            <el-image
              v-if="signPicUrl"
              :src="signPicDisplayUrl"
              fit="contain"
              class="sf-op-pop__sign-img"
              :preview-src-list="[signPicDisplayUrl]"
            />
            <div class="sf-op-pop__sign-actions">
              <el-button type="primary" size="small" @click="openSignPad">手写签名</el-button>
              <el-button
                link
                type="primary"
                size="small"
                :loading="signLoading"
                @click="loadMySignature"
              >
                使用个人中心电子签名
              </el-button>
              <el-button v-if="signPicUrl" link type="info" size="small" @click="signPicUrl = ''">
                清除
              </el-button>
            </div>
          </div>
          <div class="sf-op-pop__hint">节点要求签名；可通过手写或个人中心签名</div>
        </el-form-item>
        <div v-if="needsNextHopPick && nextNodes.length" class="sf-op-pop__succ">
          <div class="sf-op-pop__succ-row">
            <div class="sf-op-pop__succ-lab">
              <span class="sf-op-pop__succ-req">*</span>后继活动：
            </div>
            <div class="sf-op-pop__succ-main">
              <div
                v-for="n in nextNodes"
                :key="nodeId(n)"
                class="sf-op-pop__succ-block"
              >
                <el-checkbox
                  :model-value="selectedActivityId === nodeId(n)"
                  @change="(v: string | number | boolean) => setNextNode(nodeId(n), !!v)"
                >
                  <span
                    class="sf-op-pop__succ-name"
                    :class="{ 'is-on': selectedActivityId === nodeId(n) }"
                  >
                    {{ nodeName(n) }}
                  </span>
                </el-checkbox>
                <template v-if="selectedActivityId === nodeId(n)">
                  <SailPreselectApproveHint
                    :process-id="String(pickField(task, 'ProcessId', 'processId') || '')"
                    :version="String(pickField(task, 'Version', 'version') || '1')"
                    :process-instance-id="approveProcessInstanceId"
                    :activity-id="selectedActivityId"
                    @update:skip-manual-pick="v => (preselectSkipManualPick = v)"
                  />
                  <div
                    v-if="selectedNeedsPerformer && !preselectSkipManualPick"
                    class="sf-op-pop__succ-pick"
                  >
                    <SailScopePicker
                      v-model="selectedPerformers"
                      variant="box"
                      :required="needsManualPick"
                      :scope-type="approveNextScope.scopeType"
                      :scope-params="approveNextScope.scopeParams"
                      :seed-users="approveNextScope.seedUsers"
                      :context="verbScopeContext"
                      :target-activity-id="selectedActivityId"
                    />
                    <SailSelectedPerformersPanel
                      v-if="selectedPerformers.length"
                      v-model="selectedPerformers"
                      :enable-groups="true"
                      class="sf-op-pop__succ-adv"
                    />
                  </div>
                </template>
              </div>
            </div>
          </div>
        </div>
        <div class="sf-op-pop__meta">
          <el-form-item label="办理缓急" class="sf-op-pop__meta-row">
            <el-select v-model="approveHurry" style="width: 100%" placeholder="无">
              <el-option
                v-for="o in HURRY_OPTIONS"
                :key="o.value"
                :label="o.label"
                :value="o.value"
              />
            </el-select>
          </el-form-item>
          <el-form-item label="提醒方式" class="sf-op-pop__meta-row">
            <el-select
              v-model="approveRemindWays"
              multiple
              clearable
              style="width: 100%"
              placeholder="可选"
            >
              <el-option
                v-for="o in REMIND_WAY_OPTIONS"
                :key="o.value"
                :label="o.label"
                :value="o.value"
              />
            </el-select>
          </el-form-item>
          <el-form-item label="提醒内容" class="sf-op-pop__meta-row">
            <el-input
              v-model="approveTips"
              maxlength="500"
              show-word-limit
              clearable
              placeholder="下一办理人打开待办时可见"
            />
          </el-form-item>
        </div>
      </el-form>
      <template #footer>
        <el-button @click="approveVisible = false">取消</el-button>
        <el-button :type="btnType('Approve', 'success')" :loading="loading" @click="onApprove">
          {{ approveActionLabel }}
        </el-button>
      </template>
    </el-dialog>

    <!-- 驳回 -->
    <el-dialog
      v-model="rejectVisible"
      :title="btnLabel('Reject')"
      width="700px"
      align-center
      class="sf-op-verb-dialog"
      append-to-body
      destroy-on-close
      :close-on-click-modal="false"
      :close-on-press-escape="false"
    >
      <el-form label-position="top" @submit.prevent>
        <el-form-item
          :label="rejectCommentRequire ? '驳回意见（必填）' : '驳回意见'"
          :required="rejectCommentRequire"
        >
          <el-input
            v-model="rejectComment"
            type="textarea"
            :rows="3"
            :placeholder="rejectCommentRequire ? '请输入驳回意见' : '可选'"
          />
          <SailPhrasePicker
            kind="reject"
            tone="danger"
            @pick="v => (rejectComment = appendPhrase(rejectComment, v))"
          />
        </el-form-item>
        <el-form-item v-if="opinionAllowAttachment" label="批示附件">
          <div class="sf-op-write-opinion__files">
            <el-upload
              :show-file-list="false"
              :disabled="sendOpinionUploading"
              multiple
              :before-upload="onSendOpinionBeforeUpload"
            >
              <el-button :loading="sendOpinionUploading">上传附件</el-button>
            </el-upload>
            <div v-if="sendOpinionAttaches.length" class="sf-op-write-opinion__file-list">
              <el-tag
                v-for="(f, idx) in sendOpinionAttaches"
                :key="f.Url || idx"
                closable
                class="sf-op-write-opinion__file-tag"
                @close="sendOpinionAttaches.splice(idx, 1)"
              >
                {{ f.FileName || '附件' }}
              </el-tag>
            </div>
          </div>
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="rejectVisible = false">取消</el-button>
        <el-button :type="btnType('Reject', 'danger')" :loading="loading" @click="onReject">
          {{ btnLabel('Reject') }}
        </el-button>
      </template>
    </el-dialog>

    <!-- 退回 -->
    <el-dialog
      v-model="sendBackVisible"
      title="退回"
      width="700px"
      align-center
      class="sf-op-verb-dialog"
      append-to-body
      destroy-on-close
      :close-on-click-modal="false"
      :close-on-press-escape="false"
    >
      <el-form label-width="90px">
        <el-form-item label="退回节点" required>
          <el-radio-group v-model="sendBackActivityId">
            <el-radio
              v-for="n in previousNodes"
              :key="nodeId(n)"
              :value="nodeId(n)"
              :label="nodeId(n)"
            >
              {{ nodeName(n) }}
            </el-radio>
          </el-radio-group>
        </el-form-item>
        <el-form-item v-if="sendBackSeedUsers.length" label="接收人">
          <SailScopePicker
            v-model="sendBackPerformers"
            variant="box"
            multiple
            scope-type="FixedUsers"
            :seed-users="sendBackSeedUsers"
            placeholder="选择退回接收人（空=默认首人）"
          />
          <SailSelectedPerformersPanel
            v-if="sendBackPerformers.length"
            v-model="sendBackPerformers"
          />
        </el-form-item>
        <el-form-item
          :label="sendBackCommentRequire ? '意见（必填）' : '意见'"
          :required="sendBackCommentRequire"
        >
          <el-input
            v-model="sendBackComment"
            type="textarea"
            :rows="2"
            :placeholder="sendBackCommentRequire ? '请输入退回意见' : '可选；可点常用语填入'"
          />
          <SailPhrasePicker
            kind="reject"
            tone="danger"
            @pick="v => (sendBackComment = appendPhrase(sendBackComment, v))"
          />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="sendBackVisible = false">取消</el-button>
        <el-button type="danger" plain :loading="loading" @click="onSendBack">确认退回</el-button>
      </template>
    </el-dialog>

    <!-- 减签 -->
    <el-dialog
      v-model="removeVisible"
      :title="btnLabel('RemoveAssignee')"
      width="700px"
      align-center
      class="sf-op-verb-dialog"
      append-to-body
      destroy-on-close
      :close-on-click-modal="false"
      :close-on-press-escape="false"
    >
      <el-form label-width="90px">
        <el-form-item label="减签人员" required>
          <SailScopePicker
            v-model="removePerformers"
            variant="box"
            multiple
            scope-type="FixedUsers"
            :seed-users="removeSeedUsers"
            placeholder="选择要移除的未办结办理人"
          />
          <SailSelectedPerformersPanel
            v-if="removePerformers.length"
            v-model="removePerformers"
          />
        </el-form-item>
        <el-form-item label="意见">
          <el-input v-model="removeComment" type="textarea" :rows="2" placeholder="可选" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="removeVisible = false">取消</el-button>
        <el-button type="primary" :loading="loading" @click="onRemoveAssignee">确认减签</el-button>
      </template>
    </el-dialog>

    <!-- 改派：新办理人全集 -->
    <el-dialog
      v-model="changeVisible"
      :title="btnLabel('ChangeAssignee')"
      width="700px"
      align-center
      class="sf-op-verb-dialog"
      append-to-body
      destroy-on-close
      :close-on-click-modal="false"
      :close-on-press-escape="false"
    >
      <el-form label-width="100px">
        <el-form-item v-if="btnNeedsPick('ChangeAssignee')" label="办理人全集" required>
          <SailScopePicker
            v-model="changePerformers"
            variant="box"
            multiple
            :multiple-limit="btnMaxSelect('ChangeAssignee')"
            placeholder="搜索并编辑当前节点办理人"
            :seed-users="changeSeedUsers"
            :scope-type="verbScopeType('ChangeAssignee')"
            :scope-params="verbScopeParams('ChangeAssignee')"
            :context="verbScopeContext"
          />
          <SailSelectedPerformersPanel
            v-if="changePerformers.length"
            v-model="changePerformers"
          />
          <div class="sf-op-pop__hint">提交后按全集差量关旧/建新，不推进下一节点</div>
        </el-form-item>
        <el-alert
          v-else
          type="info"
          :closable="false"
          show-icon
          title="按按钮 Fixed 范围自动确定办理人全集，无需手选"
        />
        <el-form-item label="意见">
          <el-input v-model="changeComment" type="textarea" :rows="2" placeholder="可选" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="changeVisible = false">取消</el-button>
        <el-button type="primary" :loading="loading" @click="onChangeAssignee">确认改派</el-button>
      </template>
    </el-dialog>

    <!-- 加人 / 协办 / 知会：扁节点增量追加席位 -->
    <el-dialog
      v-model="addVisible"
      :title="btnLabel(addVerbId)"
      width="700px"
      align-center
      class="sf-op-verb-dialog"
      append-to-body
      destroy-on-close
      :close-on-click-modal="false"
      :close-on-press-escape="false"
    >
      <el-form label-width="100px">
        <el-form-item v-if="btnNeedsPick(addVerbId)" :label="addRolePickerLabel" required>
          <SailScopePicker
            v-model="addPerformers"
            variant="box"
            multiple
            :multiple-limit="btnMaxSelect(addVerbId)"
            :placeholder="addRolePickerPlaceholder"
            :exclude-ids="addVerbId === 'AddAssignee' ? currentAssigneeIds : []"
            :scope-type="verbScopeType(addVerbId)"
            :scope-params="verbScopeParams(addVerbId)"
            :context="verbScopeContext"
          />
          <SailSelectedPerformersPanel
            v-if="addPerformers.length"
            v-model="addPerformers"
          />
          <div class="sf-op-pop__hint">{{ addRoleHint }}</div>
        </el-form-item>
        <el-alert
          v-else
          type="info"
          :closable="false"
          show-icon
          title="按按钮 Fixed 范围自动追加，无需手选"
        />
        <el-form-item label="意见">
          <el-input v-model="addComment" type="textarea" :rows="2" placeholder="可选" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="addVisible = false">取消</el-button>
        <el-button type="primary" :loading="loading" @click="onAddRole">{{ addRoleConfirmLabel }}</el-button>
      </template>
    </el-dialog>

    <!-- 催办 -->
    <el-dialog v-model="urgeVisible" :title="btnLabel('Urge')" width="700px"
      align-center
      class="sf-op-verb-dialog"
      append-to-body
      destroy-on-close
      :close-on-click-modal="false"
      :close-on-press-escape="false"
    >
      <el-form label-width="90px">
        <el-form-item label="催办对象">
          <SailScopePicker
            v-model="urgePerformers"
            variant="box"
            multiple
            scope-type="FixedUsers"
            :seed-users="changeSeedUsers"
            placeholder="空=催本节点全部打开待办"
          />
          <div class="sf-op-pop__hint">不改待办状态，仅发催办通知</div>
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="urgeVisible = false">取消</el-button>
        <el-button type="primary" :loading="loading" @click="onUrge">确认催办</el-button>
      </template>
    </el-dialog>

    <!-- 加签（含「普通加人」UX 路由 → AddAssignee） -->
    <el-dialog v-model="signVisible" title="加签" width="700px"
      align-center
      class="sf-op-verb-dialog"
      append-to-body
      destroy-on-close
      :close-on-click-modal="false"
      :close-on-press-escape="false"
    >
      <el-form label-width="90px">
        <el-form-item label="加签类型">
          <el-radio-group v-model="signForwardType">
            <el-radio value="SignForwardParallel">并加签</el-radio>
            <el-radio value="SignForwardBefore">前加签</el-radio>
            <el-radio value="SignForwardBehind">后加签</el-radio>
            <el-radio value="AddAssignee">普通加人</el-radio>
          </el-radio-group>
          <div v-if="signForwardType === 'AddAssignee'" class="sf-op-pop__hint">
            扁节点追加普通办理人，不压加签栈；次序跟节点 Leave
          </div>
        </el-form-item>
        <el-form-item
          v-if="btnNeedsPick(signForwardType === 'AddAssignee' ? 'AddAssignee' : 'SignForward')"
          :label="signForwardType === 'AddAssignee' ? '办理人' : '加签人'"
          required
        >
          <SailScopePicker
            v-model="signPerformers"
            variant="box"
            multiple
            :multiple-limit="
              btnMaxSelect(signForwardType === 'AddAssignee' ? 'AddAssignee' : 'SignForward')
            "
            placeholder="姓名/编号/层级，空格多条件"
            :scope-type="
              verbScopeType(signForwardType === 'AddAssignee' ? 'AddAssignee' : 'SignForward')
            "
            :scope-params="
              verbScopeParams(signForwardType === 'AddAssignee' ? 'AddAssignee' : 'SignForward')
            "
            :context="verbScopeContext"
            @update:model-value="syncSignWeights"
          />
          <SailSelectedPerformersPanel
            v-if="signPerformers.length"
            v-model="signPerformers"
          />
        </el-form-item>
        <el-alert
          v-else
          type="info"
          :closable="false"
          show-icon
          title="按按钮 Fixed 范围自动确定人员，无需手选"
        />
      </el-form>
      <template #footer>
        <el-button @click="signVisible = false">取消</el-button>
        <el-button type="primary" :loading="loading" @click="onSignForward">
          {{ signForwardType === 'AddAssignee' ? '确认加人' : '确认加签' }}
        </el-button>
      </template>
    </el-dialog>

    <!-- 沟通：建参与者待办 -->
    <el-dialog v-model="consultVisible" :title="btnLabel('Consult')" width="700px"
      align-center
      class="sf-op-verb-dialog"
      append-to-body
      destroy-on-close
      :close-on-click-modal="false"
      :close-on-press-escape="false"
    >
      <el-form label-width="90px">
        <el-form-item v-if="btnNeedsPick('Consult')" label="征询对象" required>
          <SailScopePicker
            v-model="consultPerformers"
            variant="box"
            multiple
            :multiple-limit="btnMaxSelect('Consult')"
            placeholder="搜索需要反馈的人（非审批）"
            :exclude-ids="selfExcludeIds"
            :scope-type="verbScopeType('Consult')"
            :scope-params="verbScopeParams('Consult')"
            :context="verbScopeContext"
          />
          <SailSelectedPerformersPanel
            v-if="consultPerformers.length"
            v-model="consultPerformers"
          />
        </el-form-item>
        <el-alert
          v-else
          type="info"
          :closable="false"
          show-icon
          title="按按钮 Fixed 范围自动确定征询对象，无需手选"
        />
        <el-form-item label="说明">
          <el-input v-model="consultComment" type="textarea" :rows="2" placeholder="可选" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="consultVisible = false">取消</el-button>
        <el-button type="primary" :loading="loading" @click="onConsult">发起沟通</el-button>
      </template>
    </el-dialog>

    <!-- 转办：本节点交人，不流转；办完不还回 -->
    <el-dialog v-model="transferVisible" :title="btnLabel('Transfer')" width="700px"
      align-center
      class="sf-op-verb-dialog"
      append-to-body
      destroy-on-close
      :close-on-click-modal="false"
      :close-on-press-escape="false"
    >
      <el-form label-width="90px">
        <el-form-item v-if="btnNeedsPick('Transfer')" label="转办给" required>
          <SailScopePicker
            v-model="transferPerformers"
            variant="box"
            multiple
            :multiple-limit="btnMaxSelect('Transfer')"
            placeholder="搜索接收人（本人待办将结束）"
            :exclude-ids="selfExcludeIds"
            :scope-type="verbScopeType('Transfer')"
            :scope-params="verbScopeParams('Transfer')"
            :context="verbScopeContext"
          />
          <SailSelectedPerformersPanel
            v-if="transferPerformers.length"
            v-model="transferPerformers"
          />
          <div class="sf-op-pop__hint">办完不还回原办理人；需要办完还回请用「委派」</div>
        </el-form-item>
        <el-alert
          v-else
          type="info"
          :closable="false"
          show-icon
          title="按按钮 Fixed 范围自动确定接收人，无需手选"
        />
        <el-form-item label="意见">
          <el-input v-model="transferComment" type="textarea" :rows="2" placeholder="可选" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="transferVisible = false">取消</el-button>
        <el-button type="primary" :loading="loading" @click="onTransfer">确认转办</el-button>
      </template>
    </el-dialog>

    <!-- 委派：受托人办完自动还回原人 -->
    <el-dialog v-model="delegateVisible" :title="btnLabel('Delegate')" width="700px"
      align-center
      class="sf-op-verb-dialog"
      append-to-body
      destroy-on-close
      :close-on-click-modal="false"
      :close-on-press-escape="false"
    >
      <el-form label-width="90px">
        <el-form-item v-if="btnNeedsPick('Delegate')" label="受托人" required>
          <SailScopePicker
            v-model="delegatePerformers"
            variant="box"
            :multiple="false"
            placeholder="搜索代办人（仅一人）"
            :exclude-ids="selfExcludeIds"
            :scope-type="verbScopeType('Delegate')"
            :scope-params="verbScopeParams('Delegate')"
            :context="verbScopeContext"
          />
          <SailSelectedPerformersPanel
            v-if="delegatePerformers.length"
            v-model="delegatePerformers"
          />
          <div class="sf-op-pop__hint">办完自动还回原办理人；不还回请用「转办」</div>
        </el-form-item>
        <el-alert
          v-else
          type="info"
          :closable="false"
          show-icon
          title="按按钮 Fixed 范围自动确定受托人，无需手选"
        />
        <el-form-item label="意见">
          <el-input v-model="delegateComment" type="textarea" :rows="2" placeholder="可选" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="delegateVisible = false">取消</el-button>
        <el-button type="primary" :loading="loading" @click="onDelegate">确认委派</el-button>
      </template>
    </el-dialog>

    <!-- 跳转（管理） -->
    <el-dialog v-model="jumpVisible" title="跳转" width="700px"
      align-center
      class="sf-op-verb-dialog"
      append-to-body
      destroy-on-close
      :close-on-click-modal="false"
      :close-on-press-escape="false"
    >
      <el-form label-width="90px">
        <el-form-item label="目标节点" required>
          <el-select
            v-model="jumpActivityId"
            filterable
            clearable
            placeholder="选择人工任务节点"
            style="width: 100%"
          >
            <el-option
              v-for="a in jumpActivities"
              :key="String(a.ActivityId || a.activityId)"
              :label="String(a.ActivityName || a.activityName || a.ActivityId || a.activityId)"
              :value="String(a.ActivityId || a.activityId)"
            />
          </el-select>
        </el-form-item>
        <el-form-item label="办理人" required>
          <SailScopePicker
            v-model="jumpPerformers"
            variant="box"
            multiple
            placeholder="搜索办理人"
            :scope-type="verbScopeType('Jump')"
            :scope-params="verbScopeParams('Jump')"
            :context="verbScopeContext"
          />
          <SailSelectedPerformersPanel
            v-if="jumpPerformers.length"
            v-model="jumpPerformers"
          />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="jumpVisible = false">取消</el-button>
        <el-button type="primary" :loading="loading" @click="onJump">确认跳转</el-button>
      </template>
    </el-dialog>

    <!-- 抄送 -->
    <el-dialog v-model="copytoVisible" title="抄送" width="700px"
      align-center
      class="sf-op-verb-dialog"
      append-to-body
      destroy-on-close
      :close-on-click-modal="false"
      :close-on-press-escape="false"
    >
      <el-form label-width="90px">
        <el-form-item label="抄送人" required>
          <SailScopePicker
            v-model="copytoPerformers"
            variant="box"
            multiple
            placeholder="姓名/编号/层级，空格多条件"
            :scope-type="verbScopeType('Copyto')"
            :scope-params="verbScopeParams('Copyto')"
            :context="verbScopeContext"
          />
          <SailSelectedPerformersPanel
            v-if="copytoPerformers.length"
            v-model="copytoPerformers"
          />
        </el-form-item>
        <el-form-item label="原因">
          <el-input v-model="copytoReason" type="textarea" :rows="2" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="copytoVisible = false">取消</el-button>
        <el-button type="primary" :loading="loading" @click="onCopyto">确认抄送</el-button>
      </template>
    </el-dialog>

    <!-- 纯批示预写（不推进流程） -->
    <el-dialog
      v-model="writeOpinionVisible"
      :title="writeOpinionReplyTo ? '回复批示' : '写批示'"
      width="560px"
      align-center
      append-to-body
      destroy-on-close
      :close-on-click-modal="false"
    >
      <el-form label-position="top" @submit.prevent>
        <el-alert
          v-if="writeOpinionReplyTo"
          type="info"
          :closable="false"
          show-icon
          class="sf-op-write-opinion__reply"
          :title="`回复：${writeOpinionReplyHint || writeOpinionReplyTo}`"
        />
        <el-form-item v-if="showAttitudePicker" label="态度">
          <el-radio-group v-model="writeOpinionAttitude">
            <el-radio
              v-for="a in attitudeOptions"
              :key="a.code"
              :value="a.code"
              :label="a.code"
            >
              {{ a.label }}
            </el-radio>
          </el-radio-group>
        </el-form-item>
        <el-form-item label="批示意见" required>
          <SailMentionTextarea
            v-model="writeOpinionMsg"
            :rows="3"
            placeholder="请输入批示意见"
          />
          <div class="sf-op-comment-tools">
            <SailMentionAtPicker @pick="p => onWriteMentionPick(p)" />
          </div>
        </el-form-item>
        <el-form-item v-if="opinionAllowAttachment" label="附件">
          <div class="sf-op-write-opinion__files">
            <el-upload
              :show-file-list="false"
              :disabled="writeOpinionUploading"
              multiple
              :before-upload="onWriteOpinionBeforeUpload"
            >
              <el-button :loading="writeOpinionUploading">上传附件</el-button>
            </el-upload>
            <div v-if="writeOpinionAttaches.length" class="sf-op-write-opinion__file-list">
              <el-tag
                v-for="(f, idx) in writeOpinionAttaches"
                :key="f.Url || idx"
                closable
                class="sf-op-write-opinion__file-tag"
                @close="writeOpinionAttaches.splice(idx, 1)"
              >
                {{ f.FileName || '附件' }}
              </el-tag>
            </div>
          </div>
        </el-form-item>
        <el-form-item v-if="opinionRequireAuth" label="身份验证" required>
          <el-input
            v-model="writeOpinionAuthPassword"
            type="password"
            show-password
            placeholder="请输入登录密码确认"
            autocomplete="current-password"
          />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="writeOpinionVisible = false">取消</el-button>
        <el-button type="primary" :loading="loading" @click="onWriteOpinion">提交</el-button>
      </template>
    </el-dialog>

    <SailSignPadDialog ref="signPadRef" @success="onSignPadSuccess" />
  </div>
</template>

<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { ElMessage, ElMessageBox } from 'element-plus';
import {
  buttonsOperation,
  createProcessCopyto,
  getTaskActivityList,
  writeOpinion,
  verifyOpinionAuth,
  loadOpinionConditions,
  type FlowCommandContextPayload
} from '@sail/api/runtime';
import type { HostCandidateUser } from '@sail-dialect/adapters/hostUsers';
import { useSailCurrentUser } from '@sail-dialect/adapters/currentUser';
import { apiSysUserBaseInfoGet } from '@/widgets/sysext/api/system/sysuserapi.js';
import { unpackSailResult, pickField } from '@sail/utils/sailResult';
import { formValuesToConditionsForSubmit } from '@sail/utils/formCreate';
import {
  SAIL_BUTTON_OUTER_PRIORITY_MAX,
  buttonDisplayName,
  buttonMatchesPlat,
  buttonMatchesRole,
  buttonSettingOf,
  buttonSortOrder,
  buttonFlexOrder,
  bucketByPriority,
  isButtonEnabled,
  isCustomButton,
  mergeButtonsSetting,
  resolveButtonElType,
  resolveButtonPriority,
  type SailButtonElType,
  type SailButtonSetting
} from '@sail/bpmn/buttonsCatalog';
import {
  HURRY_OPTIONS,
  REMIND_WAY_KEY,
  REMIND_WAY_OPTIONS,
  mergeRowPara
} from '@sail/utils/rowPara';
import { ArrowDown } from '@element-plus/icons-vue';
import SailScopePicker from '@sail/components/handle/SailScopePicker.vue';
import SailSelectedPerformersPanel from '@sail/components/handle/SailSelectedPerformersPanel.vue';
import {
  performerId,
  performerName,
  toSailPerformer,
  type SailPerformer
} from '@sail/types/performer';
import { resolveNextNodeScope } from '@sail/utils/nextNodeScope';
import SailPhrasePicker from '@sail/components/handle/SailPhrasePicker.vue';
import SailMentionAtPicker from '@sail/components/handle/SailMentionAtPicker.vue';
import SailMentionTextarea from '@sail/components/handle/SailMentionTextarea.vue';
import SailSignPadDialog from '@sail/components/handle/SailSignPadDialog.vue';
import SailPreselectApproveHint from '@sail/components/designer/preselect/SailPreselectApproveHint.vue';
import { resolvePublicFileUrl } from '@sail/utils/publicFileUrl';
import { fetchUploadFile } from '@/service/api';

const props = withDefaults(
  defineProps<{
    task: Record<string, unknown>;
    processInstance?: Record<string, unknown> | null;
    nextNodes?: Record<string, unknown>[];
    previousNodes?: Record<string, unknown>[];
    formValues?: Record<string, unknown>;
    /** §C：field → editable|readonly|hidden|masked；有配置时仅 editable 写入 Conditions */
    fieldModes?: Record<string, string> | null;
    formRef?: { validate?: () => Promise<boolean> } | null;
    canHandle?: boolean;
    /** §J：策略允许「正常发送/通过」时为 true */
    showApprove?: boolean;
    showWithdraw?: boolean;
    showResend?: boolean;
    showClose?: boolean;
    /** 管理跳转（JumpProcess） */
    showJump?: boolean;
    /** 当前活动存在退回源（可返送）· §G */
    hasBackSrc?: boolean;
    /**
     * 会签/加签是否最后一人（Workbench IsLastTask）。
     * 非末人完成本席即可，不需下一节点选人；缺省 true 兼容旧接口。
     */
    isLastTask?: boolean;
    /** 节点 sf:ButtonsSetting（Workbench 下发） */
    buttonsSetting?: SailButtonSetting[] | null;
    /** 办理人角色：0/null 常规；1 参与者 */
    assigneeRole?: number | null;
    /** 发起人侧沟通未反馈完 */
    consultPending?: boolean;
    openParticipantCount?: number;
    /** NodePolicy.signEnable */
    signEnable?: boolean;
    /** NodePolicy.reasonRequire（批示未开时的现行意见必填） */
    reasonRequire?: boolean;
    /** 当前节点批示策略（Workbench.OpinionPolicy / XML 回落） */
    opinionPolicy?: Record<string, unknown> | null;
    /** Workbench.RemovableAssignees */
    removableAssignees?: Array<{
      TaskId?: string;
      taskId?: string;
      UserId?: string;
      userId?: string;
      UserName?: string;
      userName?: string;
    }>;
    /** Workbench.CurrentAssignees（含本人） */
    currentAssignees?: Array<{
      TaskId?: string;
      taskId?: string;
      UserId?: string;
      userId?: string;
      UserName?: string;
      userName?: string;
    }>;
    /** 挂在页头时向下弹层；底栏保持原向上弹层 */
    layout?: 'footer' | 'header';
  }>(),
  {
    canHandle: true,
    showApprove: true,
    showWithdraw: false,
    showResend: false,
    showClose: false,
    showJump: false,
    hasBackSrc: false,
    isLastTask: true,
    buttonsSetting: null,
    fieldModes: null,
    assigneeRole: null,
    consultPending: false,
    openParticipantCount: 0,
    signEnable: false,
    reasonRequire: false,
    opinionPolicy: null,
    removableAssignees: () => [],
    currentAssignees: () => [],
    layout: 'footer'
  }
);

const isHeader = computed(() => props.layout === 'header');
const emit = defineEmits<{
  done: [];
  failed: [string];
  custom: [SailButtonSetting];
  'next-nodes': [nodes: Record<string, unknown>[]];
}>();

const { userId, userName } = useSailCurrentUser();
const loading = ref(false);
const comment = ref('');
const attitude = ref('');
const rejectComment = ref('');
const approveHurry = ref(0);
const approveTips = ref('');
const approveRemindWays = ref<string[]>([]);
const signPicUrl = ref('');
const signPicDisplayUrl = computed(() => resolvePublicFileUrl(signPicUrl.value));
const signLoading = ref(false);
const signPadRef = ref<{ open: () => void } | null>(null);
const approveVisible = ref(false);
const rejectVisible = ref(false);
const removeVisible = ref(false);
const removePerformers = ref<SailPerformer[]>([]);
const removeComment = ref('');
const changeVisible = ref(false);
const changePerformers = ref<SailPerformer[]>([]);
const changeComment = ref('');
const addVisible = ref(false);
const addVerbId = ref<'AddAssignee' | 'AddAssist' | 'AddInform'>('AddAssignee');
const addPerformers = ref<SailPerformer[]>([]);
const addComment = ref('');
const addRolePickerLabel = computed(() =>
  addVerbId.value === 'AddAssist'
    ? '追加协办'
    : addVerbId.value === 'AddInform'
      ? '追加知会'
      : '追加办理人'
);
const addRolePickerPlaceholder = computed(() =>
  addVerbId.value === 'AddAssist'
    ? '搜索要追加的协办人'
    : addVerbId.value === 'AddInform'
      ? '搜索要追加的知会人'
      : '搜索要追加的办理人'
);
const addRoleHint = computed(() =>
  addVerbId.value === 'AddAssist'
    ? '仅扁节点；协办席不进 Leave、不锁主办'
    : addVerbId.value === 'AddInform'
      ? '仅扁节点；知会席无意见、不锁主办'
      : '仅扁节点；按节点 Leave 计票，不压加签栈'
);
const addRoleConfirmLabel = computed(() =>
  addVerbId.value === 'AddAssist'
    ? '确认协办'
    : addVerbId.value === 'AddInform'
      ? '确认知会'
      : '确认加人'
);
const urgeVisible = ref(false);
const urgePerformers = ref<SailPerformer[]>([]);
const signEnable = computed(() => !!props.signEnable);
const reasonRequire = computed(() => !!props.reasonRequire);

type AttitudeOpt = {
  code: string;
  label: string;
  bindVerb?: string;
  varKey?: string;
  defaultComment?: string;
};
const isVoteAttitudeModel = computed(() => {
  const m = String(
    pickField(props.opinionPolicy, 'AttitudeModel', 'attitudeModel') || ''
  ).trim();
  return /^vote$/i.test(m);
});
const attitudeOptions = computed((): AttitudeOpt[] => {
  if (isVoteAttitudeModel.value) {
    return [
      { code: 'Yes', label: '同意', varKey: 'opinionAttitude' },
      { code: 'No', label: '不同意', varKey: 'opinionAttitude' },
      { code: 'None', label: '弃权', varKey: 'opinionAttitude' }
    ];
  }
  const raw = pickField(props.opinionPolicy, 'Attitudes', 'attitudes');
  if (!Array.isArray(raw)) return [];
  return (raw as Record<string, unknown>[])
    .map(a => ({
      code: String(pickField(a, 'Code', 'code') || ''),
      label: String(pickField(a, 'Label', 'label') || pickField(a, 'Code', 'code') || ''),
      bindVerb: String(pickField(a, 'BindVerb', 'bindVerb') || '') || undefined,
      varKey: String(pickField(a, 'VarKey', 'varKey') || 'opinionAttitude'),
      defaultComment:
        String(pickField(a, 'DefaultComment', 'defaultComment') || '').trim() || undefined
    }))
    .filter(a => !!a.code);
});
const showAttitudePicker = computed(() => {
  if (isVoteAttitudeModel.value) return true;
  const show = pickField(props.opinionPolicy, 'ShowAttitude', 'showAttitude');
  const enabled = show === undefined || show === null || show === true || show === 'true';
  return enabled && attitudeOptions.value.length > 0;
});
/** 票签优先 VoteSubmit；否则 Approve */
const primarySubmitId = computed(() =>
  isVoteAttitudeModel.value && btnOn('VoteSubmit') ? 'VoteSubmit' : 'Approve'
);
const showPrimarySubmit = computed(
  () =>
    !!(
      props.showApprove &&
      btnOn(primarySubmitId.value) &&
      (primarySubmitId.value === 'Approve' || primarySubmitId.value === 'VoteSubmit')
    )
);
/** Vote 默认隐藏硬驳回（非票签节点仍露 Reject） */
const showRejectOuter = computed(() => btnOn('Reject') && !isVoteAttitudeModel.value);
const selectedAttitude = computed(() =>
  attitudeOptions.value.find(a => a.code === attitude.value)
);
function buttonFlag(id: string, key: 'commentRequire' | 'attitudeRequire'): boolean | undefined {
  const list = mergeButtonsSetting(props.buttonsSetting);
  const hit = list.find(b => String(b.id || '').toLowerCase() === String(id || '').toLowerCase());
  if (!hit) return undefined;
  return key === 'commentRequire' ? hit.commentRequire : hit.attitudeRequire;
}
/** 态度 bindVerb → 实际提交动词 Id（只改行为，不改按钮文案） */
function resolveBindVerbId(clickedId: string): string {
  const bv = String(selectedAttitude.value?.bindVerb || '').trim();
  if (!bv) return clickedId;
  const list = mergeButtonsSetting(props.buttonsSetting);
  const exact = list.find(b => String(b.id || '').toLowerCase() === bv.toLowerCase());
  if (exact?.id) return String(exact.id);
  if (/reject/i.test(bv)) return 'Reject';
  if (/sendback/i.test(bv)) return 'SendBack';
  return clickedId;
}
/** 批示办理弹窗：意见必填跟「有效提交动词」；无批示时 Approve 回落 reasonRequire */
const approveEffectiveVerb = computed(() => resolveBindVerbId('Approve'));
const approveCommentRequire = computed(() => {
  const verb = approveEffectiveVerb.value;
  const flagged = buttonFlag(verb, 'commentRequire');
  if (flagged != null) return flagged;
  if (verb === 'Approve') {
    if (showAttitudePicker.value || pickField(props.opinionPolicy, 'GroupKey', 'groupKey'))
      return false;
    return reasonRequire.value;
  }
  if (/^Reject$/i.test(verb)) return true;
  return false;
});
/** 态度必填跟有效提交动词；Vote 强制必选；无旗标时回落 Approve 按钮配置 */
const approveAttitudeRequire = computed(() => {
  if (!showAttitudePicker.value) return false;
  if (isVoteAttitudeModel.value) return true;
  const verb = approveEffectiveVerb.value;
  return buttonFlag(verb, 'attitudeRequire')
    ?? buttonFlag('Approve', 'attitudeRequire')
    ?? buttonFlag('VoteSubmit', 'attitudeRequire')
    ?? false;
});
const rejectCommentRequire = computed(() => buttonFlag('Reject', 'commentRequire') ?? true);
const sendBackCommentRequire = computed(() => buttonFlag('SendBack', 'commentRequire') ?? false);
const opinionGroupKey = computed(() =>
  String(pickField(props.opinionPolicy, 'GroupKey', 'groupKey') || '').trim()
);
const canWriteOpinion = computed(
  () =>
    !!props.canHandle &&
    assigneeRoleNum.value !== 2 &&
    !!opinionGroupKey.value &&
    !!(
      pickField(props.task, 'ActivityInstanceId', 'activityInstanceId') ||
      pickField(props.task, 'TaskId', 'taskId', 'Id', 'id')
    )
);
const writeOpinionVisible = ref(false);
const writeOpinionMsg = ref('');
const writeOpinionAttitude = ref('');
const writeOpinionReplyTo = ref('');
const writeOpinionReplyHint = ref('');
const writeOpinionAuthOk = ref(false);
const writeOpinionAuthPassword = ref('');
const writeOpinionMentions = ref<SailPerformer[]>([]);
type OpinionAttachDraft = { FileId?: string; FileName?: string; Url: string; SizeKb?: number };
const writeOpinionAttaches = ref<OpinionAttachDraft[]>([]);
const writeOpinionUploading = ref(false);
const sendOpinionAttaches = ref<OpinionAttachDraft[]>([]);
const sendOpinionUploading = ref(false);
const sendOpinionAuthPassword = ref('');
const sendOpinionMentions = ref<SailPerformer[]>([]);
const opinionRequireAuth = computed(
  () => !!(pickField(props.opinionPolicy, 'RequireAuth', 'requireAuth') === true
    || pickField(props.opinionPolicy, 'RequireAuth', 'requireAuth') === 'true')
);
const opinionAllowReply = computed(
  () => !!(pickField(props.opinionPolicy, 'AllowReply', 'allowReply') === true
    || pickField(props.opinionPolicy, 'AllowReply', 'allowReply') === 'true')
);
const opinionAllowAttachment = computed(
  () => !!(pickField(props.opinionPolicy, 'AllowAttachment', 'allowAttachment') === true
    || pickField(props.opinionPolicy, 'AllowAttachment', 'allowAttachment') === 'true')
);
const removableAssignees = computed(() => props.removableAssignees || []);
const currentAssignees = computed(() => props.currentAssignees || []);
const currentAssigneeIds = computed(() =>
  currentAssignees.value.map(u => String(u.UserId || u.userId || '')).filter(Boolean)
);
function toHostSeed(
  list: Array<Record<string, unknown> | { UserId?: string; userId?: string; UserName?: string; userName?: string }>
): HostCandidateUser[] {
  return (list || [])
    .map(u => {
      const id = String((u as any).UserId || (u as any).userId || '').trim();
      if (!id) return null;
      const name = String((u as any).UserName || (u as any).userName || id).trim() || id;
      return { UserId: id, UserName: name, Account: id } as HostCandidateUser;
    })
    .filter((x): x is HostCandidateUser => x != null);
}
const changeSeedUsers = computed(() => toHostSeed(currentAssignees.value as never[]));
const removeSeedUsers = computed(() => toHostSeed(removableAssignees.value as never[]));
const selfExcludeIds = computed(() => (userId.value ? [userId.value] : []));

async function loadMySignature() {
  signLoading.value = true;
  try {
    const res = await apiSysUserBaseInfoGet();
    const row = (res as any)?.data?.result ?? (res as any)?.result ?? res ?? {};
    const url = String(
      pickField(row, 'signature', 'Signature', 'signPicUrl', 'SignPicUrl') || ''
    ).trim();
    if (!url) {
      ElMessage.warning('个人中心尚未上传电子签名，请先到用户中心设置');
      return;
    }
    signPicUrl.value = url;
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : '加载签名失败');
  } finally {
    signLoading.value = false;
  }
}

function openSignPad() {
  signPadRef.value?.open();
}

function onSignPadSuccess(url: string) {
  signPicUrl.value = String(url || '').trim();
}

const selectedActivityId = ref('');
const selectedPerformers = ref<SailPerformer[]>([]);
const sendBackVisible = ref(false);
const sendBackActivityId = ref('');
const sendBackComment = ref('');
const sendBackPerformers = ref<SailPerformer[]>([]);
const signVisible = ref(false);
/** 前三对齐 SignForwardTypeEnum；AddAssignee 为 UX 路由（不进 SignForwardType） */
const signForwardType = ref('SignForwardParallel');
const signPerformers = ref<SailPerformer[]>([]);
/** 加签人票权；默认 1 */
const transferVisible = ref(false);
const delegateVisible = ref(false);
const delegatePerformers = ref<SailPerformer[]>([]);
const delegateComment = ref('');
const transferPerformers = ref<SailPerformer[]>([]);
const transferComment = ref('');
const consultVisible = ref(false);
const consultPerformers = ref<SailPerformer[]>([]);
const consultComment = ref('');
const ackVisible = ref(false);
const ackComment = ref('');
const copytoVisible = ref(false);
const copytoPerformers = ref<SailPerformer[]>([]);
const copytoReason = ref('');
const jumpVisible = ref(false);
const jumpActivityId = ref('');
const jumpPerformers = ref<SailPerformer[]>([]);
const jumpActivities = ref<Record<string, unknown>[]>([]);

const assigneeRoleNum = computed(() => {
  const n = Number(props.assigneeRole ?? 0);
  return Number.isFinite(n) ? n : 0;
});
const isHostSeat = computed(() => assigneeRoleNum.value === 0);
const isAssistOrInform = computed(
  () => assigneeRoleNum.value === 1 || assigneeRoleNum.value === 2
);
const buttons = computed(() =>
  mergeButtonsSetting(props.buttonsSetting).filter(
    b => buttonMatchesPlat(b, 'pc') && buttonMatchesRole(b, assigneeRoleNum.value)
  )
);
const priorityBuckets = computed(() =>
  bucketByPriority(buttons.value, { assigneeRole: assigneeRoleNum.value })
);
function btnOn(id: string) {
  return isButtonEnabled(buttons.value, id);
}
function btnLabel(id: string) {
  return buttonDisplayName(buttons.value, id);
}
function btnOrder(id: string) {
  // 先 priority 再 sort，保证「通过→返送(1/15)→退回(2/…)」而不是被同 sort 的退回插队
  return buttonFlexOrder(buttons.value, id);
}
function btnType(id: string, fallback: SailButtonElType = ''): SailButtonElType {
  return resolveButtonElType(buttons.value, id, fallback);
}
function btnPriority(id: string) {
  const hit = buttonSettingOf(buttons.value, id) || ({ id } as SailButtonSetting);
  return resolveButtonPriority(hit);
}
/** priority ≤OUTER_MAX 外露；更大进更多 */
function isOuterBtn(id: string) {
  return btnPriority(id) <= SAIL_BUTTON_OUTER_PRIORITY_MAX;
}
function isProminentBtn(id: string) {
  return btnPriority(id) <= 1;
}
/** priority 3~10：弱视文字按钮（link）；1 实心、2 浅底 */
function isTextBtn(id: string) {
  const p = btnPriority(id);
  return p >= 3 && p <= SAIL_BUTTON_OUTER_PRIORITY_MAX;
}
/** priority=1 实心；=2 浅底 plain；=3 用 link，不再 plain */
function btnPlain(id: string) {
  if (isTextBtn(id)) return false;
  return !isProminentBtn(id);
}

const outerCustomButtons = computed(() =>
  [
    ...priorityBuckets.value.prominent,
    ...priorityBuckets.value.normal,
    ...priorityBuckets.value.weak
  ].filter(isCustomButton)
);

/** 更多：低优流程动词 + 低优 Custom（仍受页面门闩约束） */
const moreMenuItems = computed(() => {
  const items: { id: string; label: string; custom?: boolean }[] = [];
  for (const b of priorityBuckets.value.more) {
    if (isCustomButton(b)) {
      items.push({ id: b.id, label: b.displayName || b.id, custom: true });
      continue;
    }
    if (!btnOn(b.id)) continue;
    if (!isVerbVisibleForPage(b.id)) continue;
    items.push({ id: b.id, label: moreLabel(b.id) });
  }
  return items;
});

/** 「更多」自身 flex order = 其中各项 sort 的最小值 */
const moreMenuOrder = computed(() => {
  const items = moreMenuItems.value;
  if (!items.length) return 9999;
  let min = Number.POSITIVE_INFINITY;
  for (const it of items) {
    const n = btnOrder(it.id);
    if (n < min) min = n;
  }
  return Number.isFinite(min) ? min : 9999;
});

function moreLabel(id: string) {
  if (id === 'Approve') return approveActionLabel.value;
  if (id === 'Resend') return resendActionLabel.value;
  return btnLabel(id);
}

function isVerbVisibleForPage(id: string): boolean {
  if (id === 'Acknowledge') return !!(props.canHandle && isAssistOrInform.value && btnOn(id));
  if (id === 'Approve' || id === 'VoteSubmit')
    return !!(
      props.canHandle &&
      isHostSeat.value &&
      props.showApprove &&
      btnOn(id) &&
      !consultPending.value &&
      (id !== 'VoteSubmit' || isVoteAttitudeModel.value)
    );
  if (id === 'Reject')
    return !!(
      props.canHandle &&
      isHostSeat.value &&
      btnOn(id) &&
      !consultPending.value &&
      !isVoteAttitudeModel.value
    );
  if (id === 'SendBack')
    return !!(props.canHandle && isHostSeat.value && btnOn(id) && !consultPending.value);
  if (
    id === 'SignForward' ||
    id === 'ChangeAssignee' ||
    id === 'AddAssignee' ||
    id === 'AddAssist' ||
    id === 'AddInform' ||
    id === 'Urge' ||
    id === 'TakeOn' ||
    id === 'Transfer' ||
    id === 'Delegate' ||
    id === 'Revise'
  )
    return !!(props.canHandle && isHostSeat.value && btnOn(id) && !consultPending.value);
  if (id === 'RemoveAssignee')
    return !!(
      props.canHandle &&
      isHostSeat.value &&
      btnOn(id) &&
      !consultPending.value &&
      removableAssignees.value.length
    );
  if (id === 'Consult' || id === 'Copyto')
    return !!(props.canHandle && isHostSeat.value && btnOn(id));
  if (id === 'RecallConsult')
    return !!(props.canHandle && isHostSeat.value && btnOn(id) && consultPending.value);
  if (id === 'Jump') return !!(props.showJump && btnOn(id));
  if (id === 'Withdraw') return !!(props.showWithdraw && btnOn(id));
  if (id === 'Resend') return !!(props.showResend && btnOn(id));
  if (id === 'Close' || id === 'Terminate' || id === 'Discard' || id === 'Reverse')
    return !!(props.showClose && btnOn(id));
  return btnOn(id);
}

function onCustomClick(b: SailButtonSetting) {
  emit('custom', b);
}

function onMoreCommand(id: string) {
  const hit = moreMenuItems.value.find(x => x.id === id);
  if (hit?.custom) {
    const snap = buttons.value.find(x => x.id === id);
    if (snap) emit('custom', snap);
    return;
  }
  openVerb(id);
}

const verbScopeContext = computed(() => ({
  processId: String(pickField(props.task, 'ProcessId', 'processId') || ''),
  version: String(pickField(props.task, 'Version', 'version') || '1'),
  processInstanceId: String(
    pickField(props.task, 'ProcessInstanceId', 'processInstanceId') ||
      pickField(props.processInstance || {}, 'ProcessInstanceId', 'processInstanceId') ||
      ''
  ),
  activityId: String(pickField(props.task, 'ActivityId', 'activityId') || '')
}));

function verbScopeType(id: string) {
  return String(buttonSettingOf(buttons.value, id)?.scopeType || '').trim();
}
function verbScopeParams(id: string) {
  return String(buttonSettingOf(buttons.value, id)?.params || '').trim();
}

function openVerb(id: string) {
  switch (id) {
    case 'Acknowledge':
      ackVisible.value = true;
      break;
    case 'Approve':
      sendOpinionAttaches.value = [];
      sendOpinionAuthPassword.value = '';
      sendOpinionMentions.value = [];
      approveVisible.value = true;
      break;
    case 'Reject':
      sendOpinionAttaches.value = [];
      rejectVisible.value = true;
      break;
    case 'SendBack':
      sendBackVisible.value = true;
      break;
    case 'SignForward':
      signVisible.value = true;
      break;
    case 'RemoveAssignee':
      removeVisible.value = true;
      break;
    case 'ChangeAssignee':
      openChangeAssignee();
      break;
    case 'AddAssignee':
    case 'AddAssist':
    case 'AddInform':
      openAddRole(id);
      break;
    case 'Urge':
      openUrge();
      break;
    case 'TakeOn':
      onTakeOn();
      break;
    case 'Transfer':
      transferVisible.value = true;
      break;
    case 'Delegate':
      delegateVisible.value = true;
      break;
    case 'Consult':
      consultVisible.value = true;
      break;
    case 'RecallConsult':
      onRecallConsult();
      break;
    case 'Copyto':
      copytoVisible.value = true;
      break;
    case 'Revise':
      onRevise();
      break;
    case 'Jump':
      openJump();
      break;
    case 'Withdraw':
      onWithdraw();
      break;
    case 'Resend':
      onResend();
      break;
    case 'Close':
      onClose();
      break;
    case 'Terminate':
      onTerminate();
      break;
    case 'Discard':
      onDiscard();
      break;
    case 'Reverse':
      onReverse();
      break;
    default:
      break;
  }
}
function btnSelectModel(id: string) {
  const m = String(buttonSettingOf(buttons.value, id)?.selectModel || 'Pick')
    .trim()
    .toLowerCase();
  return m || 'pick';
}
/** Fixed：后端按 Scope 展开，办理条不强制手选 */
function btnNeedsPick(id: string) {
  return btnSelectModel(id) !== 'fixed';
}
function btnMaxSelect(id: string) {
  const n = buttonSettingOf(buttons.value, id)?.maxSelect;
  return n != null && Number(n) > 0 ? Number(n) : 0;
}
function btnMinSelect(id: string) {
  const n = buttonSettingOf(buttons.value, id)?.minSelect;
  if (n != null && Number.isFinite(Number(n)) && Number(n) >= 0) return Number(n);
  return 1;
}
function ensureVerbSelectCount(id: string, count: number, label: string) {
  if (!btnNeedsPick(id)) return true;
  const min = btnMinSelect(id);
  const max = btnMaxSelect(id);
  if (count < min) {
    ElMessage.warning(`${label}至少选择 ${min} 人`);
    return false;
  }
  if (max > 0 && count > max) {
    ElMessage.warning(`${label}最多选择 ${max} 人`);
    return false;
  }
  return true;
}

/** @deprecated 用 isAssistOrInform；保留别名避免模板漏改 */
const isParticipant = isAssistOrInform;
const consultPending = computed(() => !!props.consultPending);
const openParticipantCount = computed(() => Number(props.openParticipantCount || 0));

/** §G：被退回后再发送 —— 正常发送 vs 返送退回人；票签用 VoteSubmit 文案 */
const approveActionLabel = computed(() => {
  if (props.hasBackSrc && props.canHandle) return '正常发送';
  if (primarySubmitId.value === 'VoteSubmit') return btnLabel('VoteSubmit') || '票签';
  return btnLabel('Approve');
});
const resendActionLabel = computed(() =>
  props.hasBackSrc ? '返送退回人' : btnLabel('Resend')
);

const nextNodes = computed(() => props.nextNodes || []);
const previousNodes = computed(() => props.previousNodes || []);
/** 非末人（会签/加签中间席）不走出节点，无需选下一办理人 */
const needsNextHopPick = computed(() => props.isLastTask !== false);

watch(
  nextNodes,
  list => {
    if (list.length && !selectedActivityId.value) selectedActivityId.value = nodeId(list[0]);
  },
  { immediate: true }
);

/** 后继活动勾选：单选语义；仅一个节点时不允许取消 */
function setNextNode(id: string, checked: boolean) {
  if (checked) {
    selectedActivityId.value = id;
    return;
  }
  if (nextNodes.value.length <= 1) {
    selectedActivityId.value = id;
    return;
  }
  if (selectedActivityId.value === id) selectedActivityId.value = '';
}

watch(
  previousNodes,
  list => {
    if (list.length && !sendBackActivityId.value) sendBackActivityId.value = nodeId(list[0]);
  },
  { immediate: true }
);

const selectedNode = computed(() =>
  nextNodes.value.find(n => nodeId(n) === selectedActivityId.value)
);
/** ActivityTypeEnum：TaskNode=4 / MultiSignNode=6 / SubProcessNode=5 需办理人；EndNode=2 等不需要 */
function nodeActivityType(n: Record<string, unknown> | undefined | null) {
  return Number(pickField(n || {}, 'ActivityType', 'activityType') || 0);
}
function nodeNeedsPerformer(n: Record<string, unknown> | undefined | null) {
  const t = nodeActivityType(n);
  return t === 4 || t === 5 || t === 6;
}
const selectedNeedsPerformer = computed(() => nodeNeedsPerformer(selectedNode.value));
const approveNextScope = computed(() =>
  resolveNextNodeScope(selectedNode.value as Record<string, unknown> | undefined)
);
const roleTreeUsers = computed(() => {
  const n = selectedNode.value;
  if (!n) return [] as Record<string, unknown>[];
  const users = (pickField<unknown[]>(n, 'Users', 'users') || []) as Record<string, unknown>[];
  return Array.isArray(users) ? users.filter(u => !!userKey(u)) : [];
});
const selectedCandidateMode = computed(() =>
  String(pickField(selectedNode.value || {}, 'CandidateMode', 'candidateMode') || '')
);
/** 下一跳已有 Preselect 表数据时跳过强制选人（独立组件探测） */
const preselectSkipManualPick = ref(false);
const approveProcessInstanceId = computed(() =>
  String(
    pickField(props.task, 'ProcessInstanceId', 'processInstanceId') ||
      pickField(props.processInstance || {}, 'ProcessInstanceId', 'processInstanceId', 'Id', 'id') ||
      ''
  )
);

// 结束/网关等不需选人；非末人跳过；anyselect/search 必选；无 Mode 时兼容旧接口
const needsManualPick = computed(() => {
  if (!needsNextHopPick.value) return false;
  if (preselectSkipManualPick.value) return false;
  if (!selectedActivityId.value || !selectedNeedsPerformer.value) return false;
  const m = selectedCandidateMode.value.toLowerCase();
  if (m === 'anyselect' || m === 'search') return true;
  if (!m) return roleTreeUsers.value.length === 0;
  return false;
});

const sendBackNode = computed(() =>
  previousNodes.value.find(n => nodeId(n) === sendBackActivityId.value)
);
const sendBackUsers = computed(() => {
  const n = sendBackNode.value;
  if (!n) return [] as Record<string, unknown>[];
  const users = (pickField<unknown[]>(n, 'Users', 'users') || []) as Record<string, unknown>[];
  return Array.isArray(users) ? users : [];
});
const sendBackSeedUsers = computed(() =>
  sendBackUsers.value
    .map(u => {
      const id = userKey(u);
      if (!id) return null;
      return { UserId: id, UserName: userLabel(u) || id, Account: id } as HostCandidateUser;
    })
    .filter((x): x is HostCandidateUser => x != null)
);

watch(
  () => props.opinionPolicy,
  () => {
    const def = String(
      pickField(props.opinionPolicy, 'DefaultComment', 'defaultComment') || ''
    );
    if (def && !comment.value) comment.value = def;
  },
  { immediate: true }
);

watch(selectedActivityId, () => {
  selectedPerformers.value = [];
});
watch(sendBackActivityId, () => {
  sendBackPerformers.value = [];
});

function nodeId(n: Record<string, unknown>) {
  return String(pickField(n, 'ActivityId', 'activityId') || '');
}
function nodeName(n: Record<string, unknown>) {
  return String(pickField(n, 'ActivityName', 'activityName') || nodeId(n));
}
/** R3：选人键优先 Account */
function userKey(u: Record<string, unknown>) {
  return String(
    pickField(u, 'Account', 'account', 'UserCode', 'userCode', 'UserId', 'userId', 'Id', 'id') || ''
  );
}
function userLabel(u: Record<string, unknown>) {
  return String(
    pickField(u, 'UserName', 'userName', 'RealName', 'realName', 'Name', 'name') || userKey(u)
  );
}

function buildContext(extra?: Partial<FlowCommandContextPayload>): FlowCommandContextPayload {
  const t = props.task;
  // 对齐 szkfpt：有字段权限时仅合并 editable；无配置则全量
  const conditions: Record<string, string> = {
    ...formValuesToConditionsForSubmit(props.formValues, props.fieldModes),
    ...(comment.value ? { comment: comment.value } : {})
  };
  // GroupKey 由引擎落轨按流程定义写入，前端不必再注入 sail.groupKey
  if (attitude.value) {
    const varKey = selectedAttitude.value?.varKey || 'opinionAttitude';
    conditions[varKey] = attitude.value;
    conditions['sail.attitude'] = attitude.value;
    conditions['opinionAttitude'] = attitude.value;
  }
  return {
    BizChannel: String(pickField(t, 'BizChannel', 'bizChannel') || ''),
    BizPK: String(pickField(t, 'BizPK', 'bizPK') || ''),
    ProcessId: String(pickField(t, 'ProcessId', 'processId') || ''),
    Version: String(pickField(t, 'Version', 'version') || '1'),
    ProcessInstanceId: approveProcessInstanceId.value || null,
    TaskId: String(pickField(t, 'TaskId', 'taskId', 'Id', 'id') || '').trim() || null,
    ActivityInstanceId:
      String(pickField(t, 'ActivityInstanceId', 'activityInstanceId') || '').trim() || null,
    Conditions: conditions,
    ...extra
  };
}

type NextPerformerPayload = {
  UserId: string;
  UserName: string;
  GroupId?: string;
  GroupName?: string;
  GroupRole?: string;
  UnitId?: string;
  UnitCode?: string;
  UnitName?: string;
  Weight?: number;
  ProxySignId?: string;
};

function withPerformerList(
  activityId: string,
  list: SailPerformer[]
): Record<string, NextPerformerPayload[]> {
  const performers = (list || []).map(p => {
    const row: NextPerformerPayload = {
      UserId: p.UserId,
      UserName: p.UserName || p.UserId,
      Weight: p.Weight != null && p.Weight > 0 ? p.Weight : 1
    };
    if (p.GroupId) row.GroupId = p.GroupId;
    if (p.GroupName) row.GroupName = p.GroupName;
    if (p.GroupRole) row.GroupRole = p.GroupRole;
    if (p.UnitId) row.UnitId = p.UnitId;
    if (p.UnitCode) row.UnitCode = p.UnitCode;
    if (p.UnitName) row.UnitName = p.UnitName;
    if (p.ProxySignId) row.ProxySignId = p.ProxySignId;
    return row;
  });
  return { [activityId]: performers };
}

/** 统一办理入口：码表 ButtonId → Host ButtonsOperation → Handler */
async function execButton(
  buttonId: string,
  context: FlowCommandContextPayload,
  okMsg: string,
  extraBody?: Record<string, unknown>
) {
  loading.value = true;
  try {
    const data = await buttonsOperation({
      ButtonId: buttonId,
      Context: context,
      ...(extraBody || {})
    });
    const r = unpackSailResult(data);
    if ((data?.Status ?? data?.status) === -1) {
      const extra = (data?.ExtraData ?? data?.extraData ?? r.entity ?? {}) as Record<string, unknown>;
      const reason = String(extra?.reasonCode ?? extra?.ReasonCode ?? '').trim();
      const msg = reason
        ? `${r.message || '操作失败'}（${reason}）`
        : r.message || '操作失败';
      ElMessage.error(msg);
      emit('failed', msg);
      return false;
    }
    ElMessage.success(r.message || okMsg);
    emit('done');
    return true;
  } catch (e: unknown) {
    const msg = e instanceof Error ? e.message : String(e);
    ElMessage.error(msg);
    emit('failed', msg);
    return false;
  } finally {
    loading.value = false;
  }
}

async function onApprove() {
  if (props.formRef?.validate) {
    try {
      await props.formRef.validate();
    } catch {
      ElMessage.warning('请完善表单');
      return;
    }
  }
  if (approveAttitudeRequire.value && !attitude.value) {
    ElMessage.warning('请选择批示态度');
    return;
  }
  if (approveCommentRequire.value && !comment.value.trim()) {
    ElMessage.warning('请输入办理意见');
    return;
  }
  if (signEnable.value && !signPicUrl.value.trim()) {
    ElMessage.warning('本节点需要签名');
    return;
  }
  const extra: Partial<FlowCommandContextPayload> = {};
  if (needsNextHopPick.value) {
    if (nextNodes.value.length && !selectedActivityId.value) {
      ElMessage.warning('请选择下一节点');
      return;
    }
    if (needsManualPick.value && !selectedPerformers.value.length) {
      ElMessage.warning('请选择下一办理人');
      return;
    }
    if (selectedActivityId.value && selectedPerformers.value.length) {
      // 分组/单位/权重/顺序均来自已选面板，不再全局广播覆盖
      extra.NextActivityPerformers = withPerformerList(
        selectedActivityId.value,
        selectedPerformers.value
      );
    } else if (selectedActivityId.value && !selectedNeedsPerformer.value) {
      // 结束等非人工节点：引擎用 NextActivityPerformers.ContainsKey 匹配后续，须占位键（可空列表）
      extra.NextActivityPerformers = { [selectedActivityId.value]: [] };
    }
  }
  extra.Hurry = Number(approveHurry.value) || 0;
  const tips = approveTips.value.trim().slice(0, 500);
  if (tips) extra.Tips = tips;
  if (approveRemindWays.value.length) {
    extra.RowPara = mergeRowPara(null, {
      [REMIND_WAY_KEY]: approveRemindWays.value.join(',')
    });
  }
  const context = buildContext(extra);
  if (signPicUrl.value.trim()) {
    context.Conditions = {
      ...(context.Conditions || {}),
      signPicUrl: signPicUrl.value.trim()
    };
  }
  // Vote：固定走 VoteSubmit|Approve，禁止 bindVerb 改道 Reject；Custom 仍可读 bindVerb
  const buttonId = isVoteAttitudeModel.value
    ? primarySubmitId.value
    : resolveBindVerbId('Approve');
  const okMsg =
    buttonId === 'Reject'
      ? '已驳回'
      : buttonId === 'SendBack'
        ? '已退回'
        : buttonId === 'VoteSubmit'
          ? '已票签'
          : '已通过';
  if (!(await ensureOpinionAuthVerified(sendOpinionAuthPassword.value))) return;
  context.Conditions = {
    ...(context.Conditions || {}),
    'sail.verbId': buttonId,
    ...(opinionRequireAuth.value ? { 'sail.authVerified': '1' } : {})
  };
  const extraBody: Record<string, unknown> = {};
  if (opinionAllowAttachment.value && sendOpinionAttaches.value.length)
    extraBody.Attachments = sendOpinionAttaches.value;
  if (sendOpinionMentions.value.length)
    extraBody.Mentions = mapOpinionMentions(sendOpinionMentions.value);
  const ok = await execButton(
    buttonId,
    context,
    okMsg,
    Object.keys(extraBody).length ? extraBody : undefined
  );
  if (ok) {
    approveVisible.value = false;
    signPicUrl.value = '';
    attitude.value = '';
    approveHurry.value = 0;
    approveTips.value = '';
    approveRemindWays.value = [];
    sendOpinionAttaches.value = [];
    sendOpinionAuthPassword.value = '';
    sendOpinionMentions.value = [];
  }
}

async function refreshNextNodesByAttitude() {
  if (!approveVisible.value) return;
  const t = props.task;
  try {
    const context = buildContext();
    const res = await loadOpinionConditions({
      Context: {
        ...context,
        TaskId: String(pickField(t, 'TaskId', 'taskId', 'Id', 'id') || '').trim() || null,
        ActivityInstanceId:
          String(pickField(t, 'ActivityInstanceId', 'activityInstanceId') || '').trim() || null,
        ProcessInstanceId:
          String(pickField(t, 'ProcessInstanceId', 'processInstanceId') || '').trim() || null
      },
      Attitude: attitude.value || undefined,
      AttitudeVarKey: selectedAttitude.value?.varKey || 'opinionAttitude',
      IncludeNextNodes: true
    });
    const packed = unpackSailResult(res);
    if (!packed.ok) return;
    const extra = (res?.ExtraData ?? res?.extraData ?? packed.entity ?? {}) as Record<
      string,
      unknown
    >;
    const nodes = (extra.NextNodes ?? extra.nextNodes ?? []) as Record<string, unknown>[];
    if (Array.isArray(nodes)) emit('next-nodes', nodes);
  } catch {
    /* 懒加载失败不挡办理 */
  }
}

function applyAttitudeDefaultComment(
  code: string,
  target: { value: string }
) {
  const hit = attitudeOptions.value.find(a => a.code === code);
  const text = String(hit?.defaultComment || '').trim();
  if (text) target.value = text;
}

watch(attitude, code => {
  applyAttitudeDefaultComment(String(code || ''), comment);
  void refreshNextNodesByAttitude();
});

watch(writeOpinionAttitude, code => {
  applyAttitudeDefaultComment(String(code || ''), writeOpinionMsg);
});

async function onSendOpinionBeforeUpload(file: File) {
  if (sendOpinionAttaches.value.length >= 20) {
    ElMessage.warning('最多 20 个附件');
    return false;
  }
  sendOpinionUploading.value = true;
  try {
    const { data: uploaded, error } = await fetchUploadFile(file);
    if (error || !uploaded) {
      ElMessage.error(
        typeof error === 'string'
          ? error
          : (error as { message?: string } | null)?.message || '附件上传失败'
      );
      return false;
    }
    const url = pickUploadUrl(uploaded);
    if (!url) {
      ElMessage.error('附件上传成功但未返回地址');
      return false;
    }
    const row = uploaded as Record<string, unknown>;
    const sizeRaw = row.sizeKb ?? row.SizeKb;
    const sizeKb = sizeRaw == null || sizeRaw === '' ? undefined : Number(sizeRaw);
    sendOpinionAttaches.value.push({
      FileId: String(row.id ?? row.Id ?? '').trim() || undefined,
      FileName:
        String(row.fileName ?? row.FileName ?? row.name ?? row.Name ?? file.name).trim() || file.name,
      Url: url,
      SizeKb: Number.isFinite(sizeKb as number) ? (sizeKb as number) : undefined
    });
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : '附件上传失败');
  } finally {
    sendOpinionUploading.value = false;
  }
  return false;
}

async function onRemoveAssignee() {
  if (!removePerformers.value.length) {
    ElMessage.warning('请选择要减签的人员');
    return;
  }
  const activityId = String(
    pickField(props.task, 'ActivityId', 'activityId') || selectedActivityId.value || 'remove'
  );
  const context = buildContext({
    NextActivityPerformers: withPerformerList(activityId, removePerformers.value)
  });
  if (removeComment.value.trim()) {
    context.Conditions = {
      ...(context.Conditions || {}),
      comment: removeComment.value.trim()
    };
  }
  const ok = await execButton('RemoveAssignee', context, '已减签');
  if (ok) {
    removeVisible.value = false;
    removePerformers.value = [];
    removeComment.value = '';
  }
}

function openChangeAssignee() {
  changePerformers.value = currentAssignees.value
    .map(u => toSailPerformer(u as Record<string, unknown>))
    .filter((x): x is SailPerformer => !!x);
  changeComment.value = '';
  changeVisible.value = true;
}

async function onChangeAssignee() {
  const activityId = String(
    pickField(props.task, 'ActivityId', 'activityId') || selectedActivityId.value || 'change'
  );
  if (btnNeedsPick('ChangeAssignee')) {
    if (
      !ensureVerbSelectCount('ChangeAssignee', changePerformers.value.length, btnLabel('ChangeAssignee'))
    ) {
      return;
    }
  }
  const context = buildContext({
    NextActivityPerformers: btnNeedsPick('ChangeAssignee')
      ? withPerformerList(activityId, changePerformers.value)
      : { [activityId]: [] }
  });
  if (changeComment.value.trim()) {
    context.Conditions = {
      ...(context.Conditions || {}),
      comment: changeComment.value.trim()
    };
  }
  const ok = await execButton('ChangeAssignee', context, '已改派');
  if (ok) {
    changeVisible.value = false;
    changePerformers.value = [];
    changeComment.value = '';
  }
}

function openAddRole(verbId: 'AddAssignee' | 'AddAssist' | 'AddInform' = 'AddAssignee') {
  addVerbId.value = verbId;
  addPerformers.value = [];
  addComment.value = '';
  addVisible.value = true;
}

async function onAddRole() {
  const verbId = addVerbId.value;
  const activityId = String(
    pickField(props.task, 'ActivityId', 'activityId') || selectedActivityId.value || 'add'
  );
  if (btnNeedsPick(verbId)) {
    if (!ensureVerbSelectCount(verbId, addPerformers.value.length, btnLabel(verbId))) {
      return;
    }
  }
  const context = buildContext({
    NextActivityPerformers: btnNeedsPick(verbId)
      ? withPerformerList(activityId, addPerformers.value)
      : { [activityId]: [] }
  });
  if (addComment.value.trim()) {
    context.Conditions = {
      ...(context.Conditions || {}),
      comment: addComment.value.trim()
    };
  }
  const doneMsg =
    verbId === 'AddAssist' ? '已加协办' : verbId === 'AddInform' ? '已加知会' : '已加人';
  const ok = await execButton(verbId, context, doneMsg);
  if (ok) {
    addVisible.value = false;
    addPerformers.value = [];
    addComment.value = '';
  }
}

function openUrge() {
  urgePerformers.value = [];
  urgeVisible.value = true;
}

async function onUrge() {
  const activityId = String(
    pickField(props.task, 'ActivityId', 'activityId') || selectedActivityId.value || 'urge'
  );
  const extra: Partial<FlowCommandContextPayload> = {};
  if (urgePerformers.value.length) {
    extra.NextActivityPerformers = withPerformerList(activityId, urgePerformers.value);
  }
  const ok = await execButton('Urge', buildContext(extra), '已催办');
  if (ok) {
    urgeVisible.value = false;
    urgePerformers.value = [];
  }
}

async function onTakeOn() {
  try {
    await ElMessageBox.confirm(
      '认领后将旁关本节点其他打开待办，仅保留你一人办理，且不自动流转。确认认领？',
      btnLabel('TakeOn'),
      { type: 'warning' }
    );
  } catch {
    return;
  }
  await execButton('TakeOn', buildContext(), '已认领');
}

function openWriteOpinion(replyTo?: string, replyHint?: string) {
  writeOpinionMsg.value = replyTo ? '' : comment.value || '';
  writeOpinionAttitude.value = attitude.value || '';
  writeOpinionReplyTo.value = replyTo || '';
  writeOpinionReplyHint.value = replyHint || '';
  writeOpinionAuthOk.value = false;
  writeOpinionAuthPassword.value = '';
  writeOpinionMentions.value = [];
  writeOpinionAttaches.value = [];
  writeOpinionVisible.value = true;
}

async function ensureOpinionAuthVerified(password: string): Promise<boolean> {
  if (!opinionRequireAuth.value) return true;
  if (!password) {
    ElMessage.warning('请输入登录密码完成身份验证');
    return false;
  }
  try {
    const res = await verifyOpinionAuth({ Password: password });
    const packed = unpackSailResult(res);
    if (!packed.ok) {
      ElMessage.error(packed.message || '身份验证失败');
      return false;
    }
    return true;
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : '身份验证失败');
    return false;
  }
}

function mapOpinionMentions(list: SailPerformer[]) {
  return list
    .map(u => {
      const id = String((u as any).UserId || (u as any).userId || '').trim();
      if (!id) return null;
      const name = String((u as any).UserName || (u as any).userName || id).trim();
      return { UserId: id, UserName: name };
    })
    .filter((x): x is { UserId: string; UserName: string } => !!x);
}

/** 常用语：追加到现有意见，不覆盖 */
function appendPhrase(current: string, phrase: string) {
  const p = String(phrase ?? '');
  if (!p) return String(current ?? '');
  const t = String(current ?? '');
  return t ? `${t}${p}` : p;
}

/** 意见正文插入「@姓名 」（末尾空格），并记入 Mentions 列表 */
function appendAtMention(text: string, name: string) {
  const tag = `@${name} `;
  const bare = `@${name}`;
  const t = text || '';
  if (!t.trim()) return tag;
  if (t.includes(bare)) return t.endsWith(bare) ? `${t} ` : t;
  return /\s$/.test(t) ? `${t}${tag}` : `${t} ${tag}`;
}

function mergeMention(list: SailPerformer[], p: SailPerformer) {
  const id = performerId(p);
  if (!id) return list;
  if (list.some(x => performerId(x) === id)) return list;
  return [...list, p];
}

function onSendMentionPick(p: SailPerformer) {
  const name = performerName(p) || p.UserId;
  comment.value = appendAtMention(comment.value, name);
  sendOpinionMentions.value = mergeMention(sendOpinionMentions.value, p);
}

function onWriteMentionPick(p: SailPerformer) {
  const name = performerName(p) || p.UserId;
  writeOpinionMsg.value = appendAtMention(writeOpinionMsg.value, name);
  writeOpinionMentions.value = mergeMention(writeOpinionMentions.value, p);
}

function pickUploadUrl(row: unknown): string {
  const r = (row || {}) as Record<string, unknown>;
  const url = String(r.url ?? r.Url ?? '').trim();
  if (url) return url;
  const path = String(r.path ?? r.Path ?? '').trim().replace(/\\/g, '/');
  if (path) return path.startsWith('/') ? path : `/uploads/${path.replace(/^\/+/, '')}`;
  return '';
}

async function onWriteOpinionBeforeUpload(file: File) {
  if (writeOpinionAttaches.value.length >= 20) {
    ElMessage.warning('最多 20 个附件');
    return false;
  }
  writeOpinionUploading.value = true;
  try {
    const { data: uploaded, error } = await fetchUploadFile(file);
    if (error || !uploaded) {
      ElMessage.error(
        typeof error === 'string'
          ? error
          : (error as { message?: string } | null)?.message || '附件上传失败'
      );
      return false;
    }
    const url = pickUploadUrl(uploaded);
    if (!url) {
      ElMessage.error('附件上传成功但未返回地址');
      return false;
    }
    const row = uploaded as Record<string, unknown>;
    const sizeRaw = row.sizeKb ?? row.SizeKb;
    const sizeKb = sizeRaw == null || sizeRaw === '' ? undefined : Number(sizeRaw);
    writeOpinionAttaches.value.push({
      FileId: String(row.id ?? row.Id ?? '').trim() || undefined,
      FileName:
        String(row.fileName ?? row.FileName ?? row.name ?? row.Name ?? file.name).trim() || file.name,
      Url: url,
      SizeKb: Number.isFinite(sizeKb as number) ? (sizeKb as number) : undefined
    });
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : '附件上传失败');
  } finally {
    writeOpinionUploading.value = false;
  }
  return false;
}

async function onWriteOpinion() {
  if (!writeOpinionMsg.value.trim()) {
    ElMessage.warning('请输入批示意见');
    return;
  }
  loading.value = true;
  try {
    if (!(await ensureOpinionAuthVerified(writeOpinionAuthPassword.value))) return;
    writeOpinionAuthOk.value = true;
    const t = props.task;
    const res = await writeOpinion({
      TaskId: String(pickField(t, 'TaskId', 'taskId', 'Id', 'id') || '').trim() || null,
      ActivityInstanceId:
        String(pickField(t, 'ActivityInstanceId', 'activityInstanceId') || '').trim() || null,
      ProcessInstanceId:
        String(pickField(t, 'ProcessInstanceId', 'processInstanceId') || '').trim() || null,
      Msg: writeOpinionMsg.value.trim(),
      Attitude: writeOpinionAttitude.value || undefined,
      GroupKey: opinionGroupKey.value || undefined,
      ReplyToTrackId: writeOpinionReplyTo.value || undefined,
      AuthVerified: opinionRequireAuth.value ? true : undefined,
      Mentions: mapOpinionMentions(writeOpinionMentions.value),
      Attachments: opinionAllowAttachment.value ? writeOpinionAttaches.value : undefined
    });
    const packed = unpackSailResult(res);
    if (!packed.ok) throw new Error(packed.message || '写批示失败');
    ElMessage.success('批示已保存');
    writeOpinionVisible.value = false;
    writeOpinionMsg.value = '';
    writeOpinionAttitude.value = '';
    writeOpinionReplyTo.value = '';
    writeOpinionReplyHint.value = '';
    writeOpinionAuthOk.value = false;
    writeOpinionAuthPassword.value = '';
    writeOpinionMentions.value = [];
    writeOpinionAttaches.value = [];
    emit('done');
  } catch (e: unknown) {
    const msg = e instanceof Error ? e.message : String(e);
    ElMessage.error(msg);
    emit('failed', msg);
  } finally {
    loading.value = false;
  }
}

async function onReject() {
  if (rejectCommentRequire.value && !rejectComment.value.trim()) {
    ElMessage.warning('请输入驳回意见');
    return;
  }
  const context = buildContext();
  context.Conditions = {
    ...(context.Conditions || {}),
    ...(rejectComment.value.trim() ? { comment: rejectComment.value.trim() } : {}),
    'sail.verbId': 'Reject'
  };
  const attachPayload =
    opinionAllowAttachment.value && sendOpinionAttaches.value.length
      ? { Attachments: sendOpinionAttaches.value }
      : undefined;
  const ok = await execButton('Reject', context, '已驳回', attachPayload);
  if (ok) {
    rejectVisible.value = false;
    rejectComment.value = '';
    sendOpinionAttaches.value = [];
  }
}

async function onSendBack() {
  if (!sendBackActivityId.value) {
    ElMessage.warning('请选择退回节点');
    return;
  }
  if (sendBackCommentRequire.value && !sendBackComment.value.trim()) {
    ElMessage.warning('请输入退回意见');
    return;
  }
  let performers = [...sendBackPerformers.value];
  if (!performers.length && sendBackSeedUsers.value.length) {
    const first = sendBackSeedUsers.value[0];
    performers = [{ UserId: first.UserId, UserName: first.UserName }];
  }
  if (!performers.length) {
    // 无候选人列表时用当前用户占位，引擎也可能自解析
    performers = [{ UserId: userId.value, UserName: userId.value }];
  }
  const context = buildContext({
    NextActivityPerformers: withPerformerList(sendBackActivityId.value, performers)
  });
  context.Conditions = {
    ...(context.Conditions || {}),
    ...(sendBackComment.value.trim() ? { comment: sendBackComment.value.trim() } : {}),
    'sail.verbId': 'SendBack'
  };
  const ok = await execButton('SendBack', context, '已退回');
  if (ok) {
    sendBackVisible.value = false;
    sendBackPerformers.value = [];
    sendBackComment.value = '';
  }
}

function syncSignWeights() {
  for (const p of signPerformers.value || []) {
    if (p.Weight == null || !(p.Weight > 0)) p.Weight = 1;
  }
}

async function onSignForward() {
  const activityId = String(
    pickField(props.task, 'ActivityId', 'activityId') || selectedActivityId.value || 'sign'
  );
  const verbId = signForwardType.value === 'AddAssignee' ? 'AddAssignee' : 'SignForward';
  if (btnNeedsPick(verbId)) {
    if (
      !ensureVerbSelectCount(
        verbId,
        signPerformers.value.length,
        signForwardType.value === 'AddAssignee' ? '办理人' : '加签人'
      )
    ) {
      return;
    }
  }
  // 普通加人：UX 融进加签对话框，底层走 AddAssignee（不传 SignForwardType）
  if (signForwardType.value === 'AddAssignee') {
    const okAdd = await execButton(
      'AddAssignee',
      buildContext({
        NextActivityPerformers: btnNeedsPick('AddAssignee')
          ? withPerformerList(activityId, signPerformers.value)
          : { [activityId]: [] }
      }),
      '已加人'
    );
    if (okAdd) {
      signVisible.value = false;
      signPerformers.value = [];
    }
    return;
  }
  syncSignWeights();
  // 只传子型：前/后由引擎写 Sequence+Count=席位数；并加签写 Parallel+Percentage=1。禁 count/1。
  const ok = await execButton(
    'SignForward',
    buildContext({
      ControlParameterSheet: {
        SignForwardType: signForwardType.value
      },
      NextActivityPerformers: btnNeedsPick('SignForward')
        ? withPerformerList(activityId, signPerformers.value)
        : { [activityId]: [] }
    }),
    '已加签'
  );
  if (ok) signVisible.value = false;
}

async function onTransfer() {
  const activityId = String(
    pickField(props.task, 'ActivityId', 'activityId') || selectedActivityId.value || 'transfer'
  );
  if (btnNeedsPick('Transfer')) {
    if (!ensureVerbSelectCount('Transfer', transferPerformers.value.length, '转办接收人')) {
      return;
    }
  }
  const context = buildContext({
    NextActivityPerformers: btnNeedsPick('Transfer')
      ? withPerformerList(activityId, transferPerformers.value)
      : { [activityId]: [] }
  });
  if (transferComment.value.trim()) {
    context.Conditions = {
      ...(context.Conditions || {}),
      comment: transferComment.value.trim()
    };
  }
  const ok = await execButton('Transfer', context, '已转办');
  if (ok) {
    transferVisible.value = false;
    transferPerformers.value = [];
    transferComment.value = '';
  }
}

async function onDelegate() {
  const activityId = String(
    pickField(props.task, 'ActivityId', 'activityId') || selectedActivityId.value || 'delegate'
  );
  if (btnNeedsPick('Delegate')) {
    if (!delegatePerformers.value.length) {
      ElMessage.warning('请选择受托人');
      return;
    }
    if (!ensureVerbSelectCount('Delegate', delegatePerformers.value.length, '受托人')) return;
  }
  const context = buildContext({
    NextActivityPerformers: btnNeedsPick('Delegate')
      ? withPerformerList(activityId, delegatePerformers.value.slice(0, 1))
      : { [activityId]: [] }
  });
  if (delegateComment.value.trim()) {
    context.Conditions = {
      ...(context.Conditions || {}),
      comment: delegateComment.value.trim()
    };
  }
  const ok = await execButton('Delegate', context, '已委派');
  if (ok) {
    delegateVisible.value = false;
    delegatePerformers.value = [];
    delegateComment.value = '';
  }
}

async function onConsult() {
  const activityId = String(
    pickField(props.task, 'ActivityId', 'activityId') || selectedActivityId.value || 'consult'
  );
  if (btnNeedsPick('Consult')) {
    if (!ensureVerbSelectCount('Consult', consultPerformers.value.length, '征询对象')) {
      return;
    }
  }
  const context = buildContext({
    NextActivityPerformers: btnNeedsPick('Consult')
      ? withPerformerList(activityId, consultPerformers.value)
      : { [activityId]: [] }
  });
  if (consultComment.value.trim()) {
    context.Conditions = {
      ...(context.Conditions || {}),
      comment: consultComment.value.trim()
    };
  }
  const ok = await execButton('Consult', context, '已发起沟通');
  if (ok) {
    consultVisible.value = false;
    consultPerformers.value = [];
    consultComment.value = '';
  }
}

async function onAcknowledge() {
  if (!ackComment.value.trim()) {
    ElMessage.warning('请填写阅办意见');
    return;
  }
  const context = buildContext({
    Conditions: { comment: ackComment.value.trim() }
  });
  const ok = await execButton('Acknowledge', context, '已阅办');
  if (ok) {
    ackVisible.value = false;
    ackComment.value = '';
  }
}

async function onRecallConsult() {
  await execButton('RecallConsult', buildContext(), '已收回沟通');
}

async function onCopyto() {
  if (!copytoPerformers.value.length) {
    ElMessage.warning('请选择抄送人');
    return;
  }
  loading.value = true;
  try {
    const t = props.task;
    const pi = props.processInstance;
    const data = await createProcessCopyto({
      Targets: copytoPerformers.value.map(p => ({
        UserId: p.UserId,
        UserName: p.UserName || p.UserId
      })),
      ProcessInstanceId: String(
        pickField(t, 'ProcessInstanceId', 'processInstanceId') ||
          pickField(pi || {}, 'ProcessInstanceId', 'processInstanceId', 'Id', 'id') ||
          ''
      ),
      ProcessId: String(pickField(t, 'ProcessId', 'processId') || ''),
      ProcessName: String(pickField(pi || {}, 'ProcessName', 'processName') || ''),
      BizPK: String(pickField(t, 'BizPK', 'bizPK') || ''),
      TaskId: String(pickField(t, 'TaskId', 'taskId', 'Id', 'id') || ''),
      TaskName: String(pickField(t, 'ActivityName', 'activityName') || ''),
      StartUserId: String(pickField(pi || {}, 'CreatedUserId', 'createdUserId') || ''),
      CreatorId: userId.value,
      CreatorName: userName.value,
      Reason: copytoReason.value || comment.value
    });
    if ((data?.Status ?? data?.status) === -1) {
      ElMessage.error(data?.Message || data?.message || '抄送失败');
      return;
    }
    ElMessage.success('已抄送');
    copytoVisible.value = false;
    copytoPerformers.value = [];
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    loading.value = false;
  }
}

async function openJump() {
  jumpActivityId.value = '';
  jumpPerformers.value = [];
  jumpActivities.value = [];
  jumpVisible.value = true;
  try {
    const data = await getTaskActivityList({
      ProcessId: String(pickField(props.task, 'ProcessId', 'processId') || ''),
      Version: String(pickField(props.task, 'Version', 'version') || '1')
    });
    const r = unpackSailResult<Record<string, unknown>[]>(data);
    if ((data?.Status ?? data?.status) === -1) {
      ElMessage.error(r.message || '加载跳转节点失败');
      return;
    }
    const list = r.entity;
    jumpActivities.value = Array.isArray(list) ? list : [];
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  }
}

async function onJump() {
  if (!jumpActivityId.value) {
    ElMessage.warning('请选择目标节点');
    return;
  }
  if (!jumpPerformers.value.length) {
    ElMessage.warning('请选择办理人');
    return;
  }
  const ok = await execButton(
    'Jump',
    buildContext({
      NextActivityPerformers: withPerformerList(jumpActivityId.value, jumpPerformers.value)
    }),
    '已跳转'
  );
  if (ok) jumpVisible.value = false;
}

async function onRevise() {
  try {
    await ElMessageBox.confirm('确认修订当前任务？', btnLabel('Revise'), { type: 'warning' });
  } catch {
    return;
  }
  await execButton('Revise', buildContext(), '已修订');
}

async function onReverse() {
  try {
    await ElMessageBox.confirm(
      '反转与退回语义不同，确认执行？',
      btnLabel('Reverse'),
      { type: 'warning' }
    );
  } catch {
    return;
  }
  await execButton('Reverse', buildContext(), '已反转');
}

async function onWithdraw() {
  try {
    await ElMessageBox.confirm('确认撤回？', btnLabel('Withdraw'), { type: 'warning' });
  } catch {
    return;
  }
  await execButton('Withdraw', buildContext(), '已撤回');
}

async function onResend() {
  await execButton(
    'Resend',
    buildContext(),
    props.hasBackSrc ? '已返送退回人' : '已重发'
  );
}

async function onClose() {
  try {
    await ElMessageBox.confirm('确认关闭流程实例？', '关闭', { type: 'warning' });
  } catch {
    return;
  }
  await execButton('Close', buildContext(), '已关闭');
}

async function onTerminate() {
  try {
    await ElMessageBox.confirm(
      '确认终止流程？运行中实例将被强制结束（≠ 关闭 / 作废）。',
      btnLabel('Terminate'),
      { type: 'warning' }
    );
  } catch {
    return;
  }
  await execButton('Terminate', buildContext(), '已终止');
}

async function onDiscard() {
  try {
    await ElMessageBox.confirm(
      '确认作废流程实例？（≠ 终止 / 关闭）',
      btnLabel('Discard'),
      { type: 'warning' }
    );
  } catch {
    return;
  }
  await execButton('Discard', buildContext(), '已作废');
}

defineExpose({
  openWriteOpinion,
  openReplyOpinion: (trackId: string, hint?: string) => {
    if (!opinionAllowReply.value) {
      ElMessage.warning('当前节点未开启批示回复');
      return;
    }
    openWriteOpinion(trackId, hint);
  }
});

</script>

<style scoped>
.sf-op-bar {
  padding: 10px 16px;
  background: transparent;
}
.sf-op-bar--header {
  padding: 0;
}
.sf-op-bar--header .sf-op-bar__actions {
  gap: 8px;
  min-height: 0;
  justify-content: flex-end;
}
.sf-op-bar__actions {
  display: flex;
  gap: 10px;
  justify-content: flex-end;
  flex-wrap: wrap;
  align-items: center;
  min-height: 40px;
}
.sf-op-bar__consult-alert {
  width: 100%;
  margin-bottom: 4px;
}
.sf-op-bar__consult-tag {
  flex-shrink: 0;
}
.sf-op-bar__sep {
  display: inline-block;
  width: 1px;
  height: 16px;
  margin: 0 2px 0 4px;
  background: var(--el-border-color);
  flex-shrink: 0;
}
.sf-op-bar__more {
  display: inline-flex;
}
.sf-op-bar__group-row {
  display: flex;
  gap: 8px;
  align-items: center;
}
.sf-op-pop__plain {
  font-size: 14px;
  color: var(--el-text-color-primary);
}
.sf-op-pop__adv {
  margin-bottom: 8px;
  border: none;
}
.sf-op-pop__adv :deep(.el-collapse-item__header) {
  height: 36px;
  font-size: 13px;
  color: var(--el-text-color-secondary);
}
.sf-op-pop__phrases {
  display: flex;
  flex-wrap: wrap;
  gap: 4px 8px;
  margin-top: 6px;
}
.sf-op-comment-tools {
  display: flex;
  align-items: center;
  gap: 4px;
  margin-top: 6px;
}
.sf-op-pop__hint {
  margin-top: 4px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
  line-height: 1.4;
}
.sf-op-pop__sign {
  display: flex;
  flex-direction: column;
  gap: 6px;
  width: 100%;
}
.sf-op-pop__sign-img {
  width: 160px;
  height: 56px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 4px;
  background: #fff;
}
.sf-op-pop__sign-actions {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 4px 8px;
}
.sf-op-pop__succ {
  margin: 4px 0 12px;
}
.sf-op-pop__succ-row {
  display: flex;
  align-items: flex-start;
  gap: 4px;
}
.sf-op-pop__succ-lab {
  flex-shrink: 0;
  line-height: 32px;
  white-space: nowrap;
  color: #282828;
  font-size: 15px;
  font-family: "Microsoft Yahei", "Open Sans", "Helvetica Neue", Helvetica, Arial, sans-serif;
}
.sf-op-pop__succ-req {
  color: var(--el-color-danger);
  margin-right: 2px;
}
.sf-op-pop__succ-main {
  flex: 1;
  min-width: 0;
}
.sf-op-pop__succ-block + .sf-op-pop__succ-block {
  margin-top: 8px;
}
.sf-op-pop__succ-name.is-on {
  color: var(--el-color-primary);
  font-weight: 500;
}
.sf-op-pop__succ-pick {
  margin: 6px 0 0 22px;
}
.sf-op-pop__succ-adv {
  margin: 6px 0 0 22px;
}
.sf-op-pop__meta {
  margin-top: 8px;
  padding-top: 8px;
  border-top: 1px solid var(--el-border-color-lighter);
}
.sf-op-pop__meta-row {
  margin-bottom: 12px;
}
.sf-op-pop__meta-row:last-child {
  margin-bottom: 0;
}
.sf-op-pop__meta-row :deep(.el-form-item__label) {
  float: none;
  display: inline-flex;
  align-items: center;
  width: 72px;
  margin: 0 8px 0 0;
  padding: 0;
  line-height: 32px;
  flex-shrink: 0;
}
.sf-op-pop__meta-row :deep(.el-form-item__content) {
  display: flex;
  align-items: center;
  margin-left: 0 !important;
  flex: 1;
  min-width: 0;
}
.sf-op-pop__meta-row.el-form-item {
  display: flex;
  flex-direction: row;
  align-items: center;
}
</style>

<!-- append-to-body 弹窗脱离 scoped；用 overlay flex 真正垂直居中（勿写 margin-top:0 钉顶） -->
<style>
.el-overlay-dialog:has(> .el-dialog.sf-op-verb-dialog) {
  display: flex !important;
  align-items: center;
  justify-content: center;
}
.el-dialog.sf-op-verb-dialog {
  margin: 0 auto !important;
  font-family: "Microsoft Yahei", "Open Sans", "Helvetica Neue", Helvetica, Arial, sans-serif;
  color: #282828;
  font-size: 15px;
}
.el-dialog.sf-op-verb-dialog > .el-dialog__body {
  min-height: 40vh;
  max-height: 70vh;
  overflow: auto;
  box-sizing: border-box;
  font-family: inherit;
  color: inherit;
  font-size: inherit;
}
.el-dialog.sf-op-verb-dialog .el-form-item__label,
.el-dialog.sf-op-verb-dialog .el-input__inner,
.el-dialog.sf-op-verb-dialog .el-textarea__inner,
.el-dialog.sf-op-verb-dialog .el-radio__label,
.el-dialog.sf-op-verb-dialog .el-checkbox__label,
.el-dialog.sf-op-verb-dialog .el-select__selected-item {
  font-family: inherit;
  color: #282828;
  font-size: 15px;
}
/* 占位符保持灰色，勿继承正文色 */
.el-dialog.sf-op-verb-dialog .el-select__placeholder,
.el-dialog.sf-op-verb-dialog .el-select__placeholder.is-transparent {
  color: var(--el-text-color-placeholder, #a8abb2) !important;
}
.el-dialog.sf-op-verb-dialog .el-input__inner::placeholder,
.el-dialog.sf-op-verb-dialog .el-textarea__inner::placeholder,
.el-dialog.sf-op-verb-dialog input::placeholder,
.el-dialog.sf-op-verb-dialog textarea::placeholder {
  color: var(--el-text-color-placeholder, #a8abb2);
  opacity: 1;
}
/* 全局 button.el-button+.el-button { margin-left:0 } 会把 footer 按钮贴死 */
.el-dialog.sf-op-verb-dialog > .el-dialog__footer {
  display: flex;
  justify-content: flex-end;
  align-items: center;
  gap: 12px;
}
.el-dialog.sf-op-verb-dialog > .el-dialog__footer button.el-button + button.el-button {
  margin-left: 0;
}
</style>
