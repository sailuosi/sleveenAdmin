<template>
  <div class="sf-node-config">
    <navpanel
      class="sf-node-config__nav"
      variant="flat"
      :navs="navItems"
      :anchors="navAnchors"
      :default-nav="navItems[0]?.anchor || navItems[0]?.id"
      height="100%"
    >
    <el-form label-width="120px" size="default" class="sf-node-config__form">
      <!-- 1 基本信息 -->
      <el-card id="sf-nc-basic" shadow="never" class="sf-node-config__card sf-node-config__card--meta">
        <template #header><span class="sf-node-config__h">基本信息</span></template>
        <el-form-item label="节点名称" required>
          <el-input v-model="model.name" clearable placeholder="必填" />
        </el-form-item>
        <el-form-item label="节点 Id">
          <el-input :model-value="model.id" disabled />
        </el-form-item>
        <el-row :gutter="12">
          <el-col :span="12">
            <el-form-item label="编码">
              <el-input v-model="model.code" clearable placeholder="sf:code" />
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="URL">
              <el-input v-model="model.url" clearable placeholder="sf:url" />
            </el-form-item>
          </el-col>
        </el-row>
        <el-form-item label="文档说明">
          <el-input v-model="model.documentation" type="textarea" :rows="2" clearable />
        </el-form-item>
        <el-form-item>
          <template #label>
            <span class="sf-nc-label-tip">
              阶段
              <el-tooltip
                content="节点业务阶段标识（sf:bizStage）。引擎不解释；宿主 Hook / 业务可按阶段分支，类似实例 BizPK 的业务自用字段。"
                placement="top"
              >
                <el-icon class="sf-nc-tip-icon"><WarningFilled /></el-icon>
              </el-tooltip>
            </span>
          </template>
          <el-input v-model="model.bizStage" clearable placeholder="sf:bizStage" />
        </el-form-item>
        <el-form-item>
          <template #label>
            <span class="sf-nc-label-tip">
              状态值
              <el-tooltip
                content="节点业务状态码（整型，sf:bizState）。引擎不解释；宿主自读，常用于业务字典映射。"
                placement="top"
              >
                <el-icon class="sf-nc-tip-icon"><WarningFilled /></el-icon>
              </el-tooltip>
            </span>
          </template>
          <el-input-number
            v-model="model.bizState"
            :step="1"
            :precision="0"
            controls-position="right"
            clearable
            style="width: 100%"
            placeholder="sf:bizState"
          />
        </el-form-item>
        <el-form-item>
          <template #label>
            <span class="sf-nc-label-tip">
              业务编码
              <el-tooltip
                content="节点业务编码（sf:bizCode）。引擎不解释；与流程实例上的 BizCode（单据编码）不同命名空间，勿混用。"
                placement="top"
              >
                <el-icon class="sf-nc-tip-icon"><WarningFilled /></el-icon>
              </el-tooltip>
            </span>
          </template>
          <el-input v-model="model.bizCode" clearable placeholder="sf:bizCode" />
        </el-form-item>
      </el-card>

      <el-card id="sf-nc-loop" shadow="never" class="sf-node-config__card sf-node-config__card--meta">
        <template #header><span class="sf-node-config__h">多实例</span></template>
        <el-row :gutter="12">
          <el-col :span="12">
            <el-form-item label="循环">
              <el-select v-model="model.loopCharacteristics" clearable style="width: 100%">
                <el-option label="无" value="" />
                <el-option label="并行" value="parallel" />
                <el-option label="串行" value="sequential" />
              </el-select>
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="基数">
              <el-input v-model="model.loopCardinality" clearable placeholder="loopCardinality" />
            </el-form-item>
          </el-col>
        </el-row>
      </el-card>

      <el-card id="sf-nc-vars" shadow="never" class="sf-node-config__card sf-node-config__card--meta">
        <template #header>
          <div class="sf-node-config__card-hd">
            <span class="sf-node-config__h">变量</span>
            <el-button size="small" type="primary" link @click="emit('edit-variables')">编辑变量</el-button>
          </div>
        </template>
        <el-alert type="info" :closable="false" show-icon title="变量存 wf_variable，不写入 BPMN XML" />
      </el-card>

      <!-- 2 审批类型（对照参照产品） -->
      <el-card id="sf-nc-approve" shadow="never" class="sf-node-config__card sf-node-config__card--approve">
        <template #header><span class="sf-node-config__h">审批类型</span></template>
        <el-radio-group v-model="model.policy.approveType">
          <el-radio :value="1">人工审批</el-radio>
          <el-radio :value="2">自动通过</el-radio>
          <el-radio :value="3">自动拒绝</el-radio>
        </el-radio-group>
        <el-alert
          v-if="model.policy.approveType === 2"
          class="sf-node-config__tip"
          type="warning"
          :closable="false"
          show-icon
          title="自动通过：不建人工待办，由锚点 Job 代办。下一跳若为「发送人自选/发起人自选」、多出口或会签，将跳过自动并回落人工。"
        />
      </el-card>

      <template v-if="model.policy.approveType === 1">
        <!-- 3 待办人定范围 -->
        <el-card id="sf-nc-assignee-scope" shadow="never" class="sf-node-config__card sf-node-config__card--assignee">
          <template #header><span class="sf-node-config__h">待办人 · 定范围</span></template>
          <el-form-item label="操作模式">
            <el-select v-model="model.assigneeSelectModel" style="width: 100%">
              <el-option
                v-for="o in selectModels"
                :key="o.value"
                :label="o.label"
                :value="o.value"
              />
            </el-select>
          </el-form-item>
          <el-form-item label="人员范围">
            <el-select v-model="model.assigneeResolveType" filterable clearable style="width: 100%">
              <el-option
                v-for="o in resolveTypes"
                :key="o.value"
                :label="o.label"
                :value="o.value"
              />
            </el-select>
          </el-form-item>
          <SailAssigneeParamsForm
            v-model="model.assigneeResolveParams"
            kind="resolve"
            :type="model.assigneeResolveType"
            :select-model="model.assigneeSelectModel"
            @edit-expression="emit('edit-resolve-expression')"
          />
          <el-alert
            type="info"
            :closable="false"
            show-icon
            title="主办（Host）定范围。selectModel=Fixed|Pick|Preselect；Scope 为空/AnyMan=任意选人。发起自选用 Preselect+allowPreselectFrom含Start。"
          />
        </el-card>

        <!-- 3a 协办 / 知会（父 Resolve 可选子块；未启用=无席） -->
        <el-card id="sf-nc-assignee-assist" shadow="never" class="sf-node-config__card sf-node-config__card--assignee">
          <template #header>
            <div class="sf-node-config__card-hd">
              <span class="sf-node-config__h">协办 · Assist</span>
              <el-switch v-model="model.assist.enabled" inline-prompt active-text="开" inactive-text="关" />
            </div>
          </template>
          <template v-if="model.assist.enabled">
            <el-form-item label="操作模式">
              <el-select v-model="model.assist.selectModel" style="width: 100%">
                <el-option
                  v-for="o in selectModels"
                  :key="o.value"
                  :label="o.label"
                  :value="o.value"
                />
              </el-select>
            </el-form-item>
            <el-form-item label="人员范围">
              <el-select v-model="model.assist.resolveType" filterable clearable style="width: 100%">
                <el-option
                  v-for="o in resolveTypes"
                  :key="o.value"
                  :label="o.label"
                  :value="o.value"
                />
              </el-select>
            </el-form-item>
            <SailAssigneeParamsForm
              v-model="model.assist.resolveParams"
              kind="resolve"
              :type="model.assist.resolveType"
              :select-model="model.assist.selectModel"
            />
          </template>
          <el-alert
            v-else
            type="info"
            :closable="false"
            show-icon
            title="未启用 = 不写 sf:assist，运行时无协办席。"
          />
        </el-card>

        <el-card id="sf-nc-assignee-inform" shadow="never" class="sf-node-config__card sf-node-config__card--assignee">
          <template #header>
            <div class="sf-node-config__card-hd">
              <span class="sf-node-config__h">知会 · Inform</span>
              <el-switch v-model="model.inform.enabled" inline-prompt active-text="开" inactive-text="关" />
            </div>
          </template>
          <template v-if="model.inform.enabled">
            <el-form-item label="操作模式">
              <el-select v-model="model.inform.selectModel" style="width: 100%">
                <el-option
                  v-for="o in selectModels"
                  :key="o.value"
                  :label="o.label"
                  :value="o.value"
                />
              </el-select>
            </el-form-item>
            <el-form-item label="人员范围">
              <el-select v-model="model.inform.resolveType" filterable clearable style="width: 100%">
                <el-option
                  v-for="o in resolveTypes"
                  :key="o.value"
                  :label="o.label"
                  :value="o.value"
                />
              </el-select>
            </el-form-item>
            <SailAssigneeParamsForm
              v-model="model.inform.resolveParams"
              kind="resolve"
              :type="model.inform.resolveType"
              :select-model="model.inform.selectModel"
            />
          </template>
          <el-alert
            v-else
            type="info"
            :closable="false"
            show-icon
            title="未启用 = 不写 sf:inform，运行时无知会席。"
          />
        </el-card>

        <!-- 3b 运行时选人器 -->
        <el-card id="sf-nc-assignee-picker" shadow="never" class="sf-node-config__card sf-node-config__card--assignee">
          <template #header><span class="sf-node-config__h">运行时 · 选人器</span></template>
          <el-form-item label="选择器">
            <el-select
              v-model="model.candidateSelectorType"
              filterable
              clearable
              placeholder="空=按 CandidateMode 推断"
              style="width: 100%"
            >
              <el-option
                v-for="o in candidateSelectorTypes"
                :key="o.value"
                :label="o.label"
                :value="o.value"
              />
            </el-select>
          </el-form-item>
          <el-form-item label="选择器参数">
            <el-input
              v-model="model.candidateSelectorParams"
              type="textarea"
              :rows="2"
              placeholder='例：{"pageSize":100} 或 {"roleIds":["r1"]}'
            />
          </el-form-item>
          <el-alert
            type="info"
            :closable="false"
            show-icon
            title="与定范围正交：HostUserSearch=远程搜人；InlineList=用预载 Users；RoleUserSearch=角色内搜索。人数&gt;100 时接口不再回传全员。"
          />
        </el-card>

        <!-- 4 办理模式 -->
        <el-card id="sf-nc-assignee-leave" shadow="never" class="sf-node-config__card sf-node-config__card--assignee">
          <template #header><span class="sf-node-config__h">待办人 · 办理模式</span></template>
          <el-form-item label="办理判定">
            <el-select v-model="model.leaveJudgeType" filterable clearable style="width: 100%">
              <el-option v-for="o in leaveTypes" :key="o.value" :label="o.label" :value="o.value" />
            </el-select>
          </el-form-item>
          <SailAssigneeParamsForm
            v-model="model.leaveJudgeParams"
            kind="leave"
            :type="model.leaveJudgeType"
          />
          <el-alert
            type="info"
            :closable="false"
            show-icon
            title="Race=或签先过；Collaborate/GroupCollaborate=同意达阈才过，否决看 vetoPolicy（缺省 Any=一票否决；Threshold/Soft 见 Params）；Captain=关卡全拒才驳回（组员否决不算）"
          />
          <el-form-item label="协办离开">
            <el-select v-model="model.roleLeaveAssist" style="width: 100%">
              <el-option
                v-for="o in roleLeaveActions"
                :key="'assist-' + o.value"
                :label="o.label"
                :value="o.value"
              />
            </el-select>
          </el-form-item>
          <el-form-item label="知会离开">
            <el-select v-model="model.roleLeaveInform" style="width: 100%">
              <el-option
                v-for="o in roleLeaveActions"
                :key="'inform-' + o.value"
                :label="o.label"
                :value="o.value"
              />
            </el-select>
          </el-form-item>
          <el-alert
            type="info"
            :closable="false"
            show-icon
            title="节点离开后未办结席：Cancel=取消；Complete=系统代阅办结；Keep=保持可继续阅知。默认协办 Cancel、知会 Keep；沟通参与者跟随协办。"
          />
        </el-card>

        <!-- 5 会签拓扑：仅会签类 Leave；并行扁平不写 MultiSign -->
        <el-card
          v-if="countersignLeave"
          id="sf-nc-assignee-multisign"
          shadow="never"
          class="sf-node-config__card sf-node-config__card--assignee"
        >
          <template #header><span class="sf-node-config__h">会签串并行</span></template>
          <el-form-item label="串并行">
            <el-select v-model="model.multiSign.mergeType" style="width: 100%">
              <el-option label="并行（扁平 1AI·N Task）" value="0" />
              <el-option label="串行（自动 SignTogether）" value="1" />
            </el-select>
          </el-form-item>
          <el-alert
            type="info"
            :closable="false"
            show-icon
            title="完成条件只认办理模式 Params（completeCount/completeRate）。加签是办理时动作，不是节点类型。"
          />
        </el-card>

        <!-- 6 参与者 -->
        <el-card id="sf-nc-assignee-performers" shadow="never" class="sf-node-config__card sf-node-config__card--assignee">
          <template #header>
            <div class="sf-node-config__card-hd">
              <span class="sf-node-config__h">参与者</span>
              <el-button size="small" type="primary" link @click="emit('pick-performer')">添加</el-button>
            </div>
          </template>
          <el-table :data="model.performers" size="small" empty-text="暂无参与者">
            <el-table-column prop="name" label="名称" min-width="100" />
            <el-table-column prop="outerType" label="类型" width="80" />
            <el-table-column prop="outerId" label="Id" min-width="100" show-overflow-tooltip />
            <el-table-column label="" width="64">
              <template #default="{ $index }">
                <el-button link type="danger" @click="model.performers.splice($index, 1)">删</el-button>
              </template>
            </el-table-column>
          </el-table>
        </el-card>

        <!-- 7 表单 -->
        <el-card id="sf-nc-form" shadow="never" class="sf-node-config__card sf-node-config__card--form">
          <template #header>
            <div class="sf-node-config__card-hd">
              <span class="sf-node-config__h">表单</span>
              <el-button size="small" type="primary" link @click="emit('pick-form')">绑定表单</el-button>
            </div>
          </template>
          <el-table :data="model.forms" size="small" empty-text="未绑定表单">
            <el-table-column prop="name" label="名称" min-width="120" />
            <el-table-column prop="outerId" label="FormId" width="100" />
            <el-table-column prop="outerCode" label="编码" min-width="100" />
            <el-table-column label="" width="64">
              <template #default="{ $index }">
                <el-button link type="danger" @click="model.forms.splice($index, 1)">删</el-button>
              </template>
            </el-table-column>
          </el-table>
        </el-card>

        <!-- 8 操作按钮：仿真 + 按优先级分组拖拽 -->
        <el-card id="sf-nc-buttons" shadow="never" class="sf-node-config__card sf-node-config__card--form">
          <template #header><span class="sf-node-config__h">操作按钮设置</span></template>
          <SailButtonsSimBar :buttons="model.buttons || []" @configure="openButtonConfig" />
          <SailButtonsConfigEditor
            v-model="model.buttons"
            @configure="openButtonConfig"
            @created-custom="openButtonConfig"
          />
          <SailButtonConfigDialog
            v-model="buttonDialogVisible"
            :button="editingButton"
            @confirm="applyButtonConfig"
            @remove="removeButton"
          />
        </el-card>

        <!-- 9 拒绝 / 空人 / 同人 / 签名 / 意见 / 跳过 / 超时 -->
        <el-card id="sf-nc-reject" shadow="never" class="sf-node-config__card sf-node-config__card--policy">
          <template #header><span class="sf-node-config__h">审批人拒绝时（极简驳回，不选手/选人）</span></template>
          <el-radio-group v-model="model.policy.rejectHandlerType" class="sf-node-config__col">
            <el-radio :value="3">退回上一节点（默认）</el-radio>
            <el-radio :value="4">退回发起节点</el-radio>
            <el-radio :value="1">终止流程</el-radio>
            <el-radio :value="2">退回指定节点</el-radio>
          </el-radio-group>
          <el-form-item v-if="model.policy.rejectHandlerType === 2" label="驳回节点" class="mt">
            <el-input v-model="model.policy.returnNodeId" clearable placeholder="ActivityId（历史已办节点）" />
          </el-form-item>
          <p class="sf-node-config__hint">
            驳回由引擎按配置自动落点；与「退回」不同——退回可选手动目标与再发送方式。
          </p>
        </el-card>

        <el-card id="sf-nc-sendback" shadow="never" class="sf-node-config__card sf-node-config__card--policy">
          <template #header><span class="sf-node-config__h">退回策略（两维）</span></template>
          <el-form-item label="退回目标">
            <el-radio-group v-model="model.policy.sendBackTarget" class="sf-node-config__col">
              <el-radio value="Prev">上一节点</el-radio>
              <el-radio value="Starter">发起人节点（默认）</el-radio>
              <el-radio value="History">自选历史节点</el-radio>
            </el-radio-group>
          </el-form-item>
          <el-form-item label="再发送">
            <el-radio-group v-model="model.policy.resubmitMode" class="sf-node-config__col">
              <el-radio value="ReturnToSender">返送退回人（默认）</el-radio>
              <el-radio value="ForwardNormal">正常发送（沿下一跳）</el-radio>
              <el-radio value="UserChoose">办理人自选（通过与返送均显示）</el-radio>
            </el-radio-group>
          </el-form-item>
          <div class="sf-node-config__hint">
            两维正交：先定「退到哪」，再定「改完怎么走」。落盘
            <code>sf:NodePolicy.json</code>；「自选」时办理台同时露出通过与返送。
          </div>
        </el-card>

        <el-card id="sf-nc-empty" shadow="never" class="sf-node-config__card sf-node-config__card--policy">
          <template #header><span class="sf-node-config__h">审批人为空时</span></template>
          <el-radio-group v-model="model.policy.assignEmptyHandlerType" class="sf-node-config__col">
            <el-radio :value="2">自动拒绝（默认）</el-radio>
            <el-radio :value="1">自动通过</el-radio>
            <el-radio :value="3">指定人员</el-radio>
            <el-radio :value="4">转交流程管理员</el-radio>
          </el-radio-group>
          <el-form-item v-if="model.policy.assignEmptyHandlerType === 3" label="指定用户" class="mt">
            <el-select
              v-model="model.policy.assignEmptyUserIds"
              multiple
              filterable
              allow-create
              default-first-option
              style="width: 100%"
              placeholder="输入或选择 Account"
            >
              <el-option v-for="u in users" :key="u" :label="u" :value="u" />
            </el-select>
          </el-form-item>
        </el-card>

        <el-card id="sf-nc-sameuser" shadow="never" class="sf-node-config__card sf-node-config__card--policy">
          <template #header><span class="sf-node-config__h">审批人与发起人为同一人时</span></template>
          <el-radio-group v-model="model.policy.assignStartUserHandlerType" class="sf-node-config__col">
            <el-radio :value="1">由发起人自己审批</el-radio>
            <el-radio :value="2">自动跳过</el-radio>
            <el-radio :value="3">按指定待办人策略重新算人</el-radio>
          </el-radio-group>
          <template v-if="model.policy.assignStartUserHandlerType === 3">
            <el-form-item label="换人策略" class="mt">
              <el-select
                v-model="model.policy.assignStartResolveType"
                filterable
                allow-create
                default-first-option
                style="width: 100%"
                placeholder="如 deptBoss / RoleGroup"
              >
                <el-option
                  v-for="o in resolveTypes"
                  :key="o.value"
                  :label="o.label"
                  :value="o.value"
                />
              </el-select>
            </el-form-item>
            <SailAssigneeParamsForm
              v-model="model.policy.assignStartResolveParams"
              kind="resolve"
              :type="model.policy.assignStartResolveType"
            />
            <el-alert
              type="info"
              :closable="false"
              show-icon
              class="mt"
              title="与主定范围同一套 Type 码；运行时走管道 Registry（默认 deptBoss=部门领导）"
            />
          </template>
        </el-card>

        <el-card id="sf-nc-opinion" shadow="never" class="sf-node-config__card sf-node-config__card--policy">
          <template #header><span class="sf-node-config__h">批示意见</span></template>
          <el-alert
            v-if="!model.wallEnabled"
            type="info"
            :closable="false"
            show-icon
            class="sf-node-config__tip"
            title="流程未启用批示区或无分组：请先在流程属性配置分组字典。"
          />
          <template v-else>
            <el-form-item label="所属分组">
              <el-select
                v-model="model.opinion.groupKey"
                clearable
                filterable
                placeholder="空=本节点意见不进墙"
                style="width: 100%"
                @change="onOpinionGroupKeyChange"
              >
                <el-option
                  v-for="g in model.wallGroups"
                  :key="g.key"
                  :label="`${g.title || g.key}（${g.key}）`"
                  :value="g.key"
                />
              </el-select>
            </el-form-item>
            <el-form-item label="墙上动词">
              <el-checkbox-group v-model="opinionWallVerbsModel" class="sf-node-config__wallverbs">
                <el-checkbox
                  v-for="opt in wallVerbOptions"
                  :key="opt.id"
                  :label="opt.id"
                  :value="opt.id"
                >
                  {{ opt.label }}（{{ opt.id }}）
                </el-checkbox>
              </el-checkbox-group>
              <p class="sf-node-config__hint">勾选要在批示墙上显示的办理动词轨迹；空未配=全部显示。</p>
            </el-form-item>
            <el-form-item label="展示态度">
              <el-switch v-model="model.opinion.showAttitude" active-text="是" inactive-text="否" />
            </el-form-item>
            <el-form-item label="票签">
              <el-switch
                :model-value="/^vote$/i.test(model.opinion.attitudeModel || '')"
                active-text="Vote"
                inactive-text="Custom"
                @change="onVoteModelChange"
              />
              <el-button
                size="small"
                type="primary"
                plain
                style="margin-left: 8px"
                @click="applyVoteTemplate"
              >
                一键票签模板
              </el-button>
              <p class="sf-node-config__hint">
                Vote：固定 Yes/No/None，禁 bindVerb；模板写入 completeRate + vetoPolicy=Threshold + VoteSubmit。
              </p>
            </el-form-item>
            <el-form-item label="允许回复">
              <el-switch v-model="model.opinion.allowReply" active-text="是" inactive-text="否" />
            </el-form-item>
            <el-form-item label="允许附件">
              <el-switch v-model="model.opinion.allowAttachment" active-text="是" inactive-text="否" />
            </el-form-item>
            <el-form-item label="身份验证">
              <el-switch v-model="model.opinion.requireAuth" active-text="是" inactive-text="否" />
            </el-form-item>
            <el-form-item label="同人模式">
              <el-select v-model="model.opinion.sameUserMode" style="width: 100%">
                <el-option label="全部显示（ShowAll）" value="ShowAll" />
                <el-option label="仅最新（ShowLatest）" value="ShowLatest" />
              </el-select>
            </el-form-item>
            <el-form-item label="默认意见">
              <el-input v-model="model.opinion.defaultComment" clearable placeholder="打开办理弹窗预填" />
            </el-form-item>
            <el-form-item label="落款字段">
              <el-input v-model="model.opinion.signFields" clearable placeholder="name,date,time" />
            </el-form-item>
            <el-form-item v-if="/^vote$/i.test(model.opinion.attitudeModel || '')" label="态度选项">
              <p class="sf-node-config__hint">票签固定：同意 / 不同意 / 弃权（Yes · No · None）</p>
            </el-form-item>
            <el-form-item v-else label="态度选项">
              <div class="sf-node-config__attitudes">
                <div
                  v-for="(a, i) in model.opinion.attitudes"
                  :key="i"
                  class="sf-node-config__attitude-row"
                >
                  <el-input v-model="a.code" size="small" placeholder="code" />
                  <el-input v-model="a.label" size="small" placeholder="标签" />
                  <el-input v-model="a.bindVerb" size="small" placeholder="bindVerb" />
                  <el-select v-model="a.seatEffect" clearable size="small" placeholder="seatEffect" style="width: 110px">
                    <el-option label="Agreed" value="Agreed" />
                    <el-option label="Refused" value="Refused" />
                    <el-option label="Abstain" value="Abstain" />
                  </el-select>
                  <el-input
                    v-model="a.defaultComment"
                    size="small"
                    clearable
                    placeholder="默认意见"
                  />
                  <el-button link type="danger" size="small" @click="model.opinion.attitudes.splice(i, 1)">
                    删
                  </el-button>
                </div>
                <el-button size="small" type="primary" plain @click="addAttitude">+ 态度</el-button>
                <p class="sf-node-config__hint">
                  意见/态度必填在按钮配置里勾选；bindVerb 仅改提交行为；seatEffect 写会签席位。
                </p>
              </div>
            </el-form-item>
          </template>
        </el-card>

        <el-card id="sf-nc-sign" shadow="never" class="sf-node-config__card sf-node-config__card--policy">
          <template #header><span class="sf-node-config__h">签名 / 意见 / 跳过</span></template>
          <el-form-item label="需要签名">
            <el-switch v-model="model.policy.signEnable" active-text="是" inactive-text="否" />
          </el-form-item>
          <el-form-item label="审批意见">
            <el-switch
              v-model="model.policy.reasonRequire"
              active-text="必填"
              inactive-text="非必填"
            />
            <p class="sf-node-config__hint">批示有效时以按钮「意见必填」为准；此项为回落。</p>
          </el-form-item>
          <el-form-item label="跳过表达式">
            <el-input v-model="model.policy.skipExpression" type="textarea" :rows="2" />
          </el-form-item>
        </el-card>

        <el-card id="sf-nc-timeout" shadow="never" class="sf-node-config__card sf-node-config__card--policy">
          <template #header><span class="sf-node-config__h">审批人超时未处理时</span></template>
          <p class="sf-node-config__hint">
            产品超时策略（提醒/自动同意/拒绝），由 Host 作业消费。属性面板「逾期时长」写的是
            <code>sf:Boundaries</code> ISO8601，只打 Overdue 时刻、不执行本策略；两套可并存，启用本项时以更早截止为准。
          </p>
          <el-form-item label="启用">
            <el-switch v-model="model.policy.timeoutHandlerEnable" />
          </el-form-item>
          <template v-if="model.policy.timeoutHandlerEnable">
            <el-form-item label="执行动作">
              <el-radio-group v-model="model.policy.timeoutHandlerType">
                <el-radio-button :value="1">自动提醒</el-radio-button>
                <el-radio-button :value="2">自动同意</el-radio-button>
                <el-radio-button :value="3">自动拒绝</el-radio-button>
              </el-radio-group>
            </el-form-item>
            <el-form-item label="超时时间">
              <div class="sf-node-config__inline">
                <span>超过</span>
                <el-input-number v-model="model.policy.timeDuration" :min="1" />
                <el-select v-model="model.policy.timeUnit" style="width: 100px">
                  <el-option label="分钟" :value="1" />
                  <el-option label="小时" :value="2" />
                  <el-option label="天" :value="3" />
                </el-select>
                <span>未处理</span>
              </div>
            </el-form-item>
            <el-form-item v-if="model.policy.timeoutHandlerType === 1" label="提醒次数">
              <el-input-number v-model="model.policy.maxRemindCount" :min="1" :max="10" />
            </el-form-item>
          </template>
        </el-card>

        <!-- 10 字段权限 -->
        <el-card id="sf-nc-fields" shadow="never" class="sf-node-config__card sf-node-config__card--form">
          <template #header>
            <div class="sf-node-config__card-hd">
              <span class="sf-node-config__h">表单字段权限</span>
              <el-button size="small" link @click="addFieldPerm">添加字段</el-button>
            </div>
          </template>
          <el-table :data="model.policy.fieldsPermission" size="small" empty-text="无字段权限项">
            <el-table-column label="字段" min-width="100">
              <template #default="{ row }">
                <el-input v-model="row.field" size="small" />
              </template>
            </el-table-column>
            <el-table-column label="标题" min-width="100">
              <template #default="{ row }">
                <el-input v-model="row.title" size="small" />
              </template>
            </el-table-column>
            <el-table-column label="编辑性" width="130">
              <template #default="{ row }">
                <el-select v-model="row.permission" size="small" style="width: 110px">
                  <el-option
                    v-for="opt in fieldModeOptions"
                    :key="opt.value"
                    :label="opt.label"
                    :value="opt.value"
                  />
                </el-select>
              </template>
            </el-table-column>
            <el-table-column width="56">
              <template #default="{ $index }">
                <el-button
                  link
                  type="danger"
                  @click="model.policy.fieldsPermission.splice($index, 1)"
                >
                  删
                </el-button>
              </template>
            </el-table-column>
          </el-table>
        </el-card>

        <!-- 11 通知 -->
        <el-card id="sf-nc-notify" shadow="never" class="sf-node-config__card sf-node-config__card--notify">
          <template #header>
            <div class="sf-node-config__card-hd">
              <span class="sf-node-config__h">通知收件人</span>
              <el-button size="small" type="primary" link @click="emit('pick-notify')">添加</el-button>
            </div>
          </template>
          <el-table :data="model.notifications" size="small" empty-text="无通知人">
            <el-table-column prop="name" label="名称" min-width="120" />
            <el-table-column prop="outerId" label="Id" min-width="100" />
            <el-table-column width="64">
              <template #default="{ $index }">
                <el-button link type="danger" @click="model.notifications.splice($index, 1)">
                  删
                </el-button>
              </template>
            </el-table-column>
          </el-table>
        </el-card>

        <!-- 12 动作 -->
        <el-card id="sf-nc-actions" shadow="never" class="sf-node-config__card sf-node-config__card--notify">
          <template #header>
            <div class="sf-node-config__card-hd">
              <span class="sf-node-config__h">节点动作 (sf:Actions)</span>
              <el-button size="small" link @click="addAction">添加</el-button>
            </div>
          </template>
          <div v-for="(act, i) in model.actions" :key="i" class="sf-node-config__action">
            <el-row :gutter="8">
              <el-col :span="8">
                <el-select v-model="act.fireType" placeholder="时机" style="width: 100%">
                  <el-option label="默认" value="0" />
                  <el-option label="之前" value="1" />
                  <el-option label="之后" value="2" />
                </el-select>
              </el-col>
              <el-col :span="8">
                <el-select v-model="act.methodType" placeholder="方法" style="width: 100%">
                  <el-option label="默认" value="0" />
                  <el-option label="WebApi" value="1" />
                  <el-option label="LocalService" value="2" />
                  <el-option label="CSharpLibrary" value="3" />
                  <el-option label="SQL" value="4" />
                </el-select>
              </el-col>
              <el-col :span="6">
                <el-button link type="danger" @click="model.actions.splice(i, 1)">删除</el-button>
              </el-col>
            </el-row>
            <el-input
              v-model="act.expression"
              class="mt"
              type="textarea"
              :rows="2"
              placeholder="表达式 / URL"
            />
            <el-input v-model="act.argus" class="mt" placeholder="参数" />
          </div>
          <el-empty v-if="!model.actions.length" description="无动作" :image-size="48" />
        </el-card>
      </template>
    </el-form>
    </navpanel>
  </div>
</template>

<script setup lang="ts">
import {
  CANDIDATE_SELECTOR_OPTIONS,
  LEAVE_TYPE_OPTIONS,
  RESOLVE_TYPE_OPTIONS,
  SELECT_MODEL_OPTIONS
} from '@sail/bpmn/assignee/types';
import type { SailButtonSetting } from '@sail/bpmn/buttonsCatalog';
import type { SailNodeConfigModel } from '@sail/bpmn/nodeConfig/types';
import {
  defaultWallVerbIds,
  wallVerbOptionsFromButtons
} from '@sail/bpmn/utils/opinionUtil';
import SailAssigneeParamsForm from '@sail/components/designer/assignee/SailAssigneeParamsForm.vue';
import SailButtonConfigDialog from '@sail/components/designer/nodeConfig/SailButtonConfigDialog.vue';
import SailButtonsConfigEditor from '@sail/components/designer/nodeConfig/SailButtonsConfigEditor.vue';
import SailButtonsSimBar from '@sail/components/designer/nodeConfig/SailButtonsSimBar.vue';
import { SAIL_FIELD_MODE_OPTIONS } from '@sail/utils/fieldModes';
import { WarningFilled } from '@element-plus/icons-vue';
import navpanel from '@/ui/panels/navpanel.vue';
import { computed, ref, watch } from 'vue';

defineOptions({ name: 'SailNodeConfigPanel' });

type NavItem = {
  title: string;
  id: string;
  anchor: string;
  /** 装饰色条 / 强调色，对齐卡片 --sf-nc-card-accent */
  color?: string;
  /** 标题色，对齐卡片 --sf-nc-card-title */
  titleColor?: string;
  children?: NavItem[];
};

/** 与卡片色系一致：meta / approve / assignee / form / policy / notify */
const NAV_TONE = {
  meta: { color: '#3b82f6', titleColor: '#1e3a5f' },
  approve: { color: '#2563eb', titleColor: '#1e40af' },
  assignee: { color: '#16a34a', titleColor: '#14532d' },
  form: { color: '#0891b2', titleColor: '#155e75' },
  policy: { color: '#ea580c', titleColor: '#9a3412' },
  notify: { color: '#7c3aed', titleColor: '#5b21b6' }
} as const;

function navLeaf(
  title: string,
  id: string,
  tone?: { color: string; titleColor: string }
): NavItem {
  return {
    title,
    id,
    anchor: id,
    ...(tone ? { color: tone.color, titleColor: tone.titleColor } : {})
  };
}

function navGroup(
  title: string,
  id: string,
  anchor: string,
  children: NavItem[],
  tone: { color: string; titleColor: string }
): NavItem {
  return {
    title,
    id,
    anchor,
    color: tone.color,
    titleColor: tone.titleColor,
    children: children.map(c => ({
      ...c,
      color: c.color || tone.color,
      titleColor: c.titleColor || tone.titleColor
    }))
  };
}

const model = defineModel<SailNodeConfigModel>({ required: true });

defineProps<{ users?: string[] }>();

const emit = defineEmits<{
  'pick-performer': [];
  'pick-form': [];
  'pick-notify': [];
  'edit-resolve-expression': [];
  'edit-variables': [];
}>();

const selectModels = SELECT_MODEL_OPTIONS;
const resolveTypes = RESOLVE_TYPE_OPTIONS;
const leaveTypes = LEAVE_TYPE_OPTIONS;
const roleLeaveActions = [
  { value: 'Cancel', label: 'Cancel · 取消' },
  { value: 'Complete', label: 'Complete · 系统代阅' },
  { value: 'Keep', label: 'Keep · 保持待办' }
];

/** OrgRelative 默认 Fixed（相对规则固定派发） */
watch(
  () => model.value.assigneeResolveType,
  t => {
    if (t === 'OrgRelative' && model.value.assigneeSelectModel !== 'Fixed') {
      model.value.assigneeSelectModel = 'Fixed';
    }
  }
);
const countersignLeave = computed(() => {
  const t = model.value.leaveJudgeType;
  return t === 'Collaborate' || t === 'GroupCollaborate' || t === 'Captain';
});
const candidateSelectorTypes = CANDIDATE_SELECTOR_OPTIONS;
const fieldModeOptions = SAIL_FIELD_MODE_OPTIONS;

const isManualApprove = computed(() => model.value.policy.approveType === 1);

const navItems = computed((): NavItem[] => {
  const items: NavItem[] = [
    navGroup(
      '基本',
      'sf-nc-g-basic',
      'sf-nc-basic',
      [
        navLeaf('基本信息', 'sf-nc-basic'),
        navLeaf('多实例', 'sf-nc-loop'),
        navLeaf('变量', 'sf-nc-vars')
      ],
      NAV_TONE.meta
    ),
    navLeaf('审批类型', 'sf-nc-approve', NAV_TONE.approve)
  ];

  if (isManualApprove.value) {
    const assigneeChildren = [
      navLeaf('定范围', 'sf-nc-assignee-scope'),
      navLeaf('协办', 'sf-nc-assignee-assist'),
      navLeaf('知会', 'sf-nc-assignee-inform'),
      navLeaf('选人器', 'sf-nc-assignee-picker'),
      navLeaf('办理模式', 'sf-nc-assignee-leave')
    ];
    if (countersignLeave.value) {
      assigneeChildren.push(navLeaf('会签', 'sf-nc-assignee-multisign'));
    }
    assigneeChildren.push(navLeaf('参与者', 'sf-nc-assignee-performers'));
    items.push(
      navGroup(
        '待办人',
        'sf-nc-g-assignee',
        'sf-nc-assignee-scope',
        assigneeChildren,
        NAV_TONE.assignee
      )
    );
    items.push(
      navGroup(
        '表单按钮',
        'sf-nc-g-form',
        'sf-nc-form',
        [
          navLeaf('表单', 'sf-nc-form'),
          navLeaf('操作按钮', 'sf-nc-buttons'),
          navLeaf('字段权限', 'sf-nc-fields')
        ],
        NAV_TONE.form
      )
    );
    items.push(
      navGroup(
        '办理策略',
        'sf-nc-g-policy',
        'sf-nc-reject',
        [
          navLeaf('拒绝', 'sf-nc-reject'),
          navLeaf('退回', 'sf-nc-sendback'),
          navLeaf('空人', 'sf-nc-empty'),
          navLeaf('同人', 'sf-nc-sameuser'),
          navLeaf('超时', 'sf-nc-timeout'),
          navLeaf('签名跳过', 'sf-nc-sign')
        ],
        NAV_TONE.policy
      )
    );
    items.push(navLeaf('批示意见', 'sf-nc-opinion', NAV_TONE.policy));
    items.push(
      navGroup(
        '通知动作',
        'sf-nc-g-notify',
        'sf-nc-notify',
        [navLeaf('通知', 'sf-nc-notify'), navLeaf('节点动作', 'sf-nc-actions')],
        NAV_TONE.notify
      )
    );
  }

  return items;
});

const navAnchors = computed(() => {
  const ids: string[] = [];
  const walk = (list: NavItem[]) => {
    for (const n of list) {
      ids.push(n.anchor);
      if (n.children?.length) walk(n.children);
    }
  };
  walk(navItems.value);
  return [...new Set(ids)];
});

const buttonDialogVisible = ref(false);
const editingButtonId = ref<string | null>(null);

const editingButton = computed(() => {
  const id = editingButtonId.value;
  if (!id) return null;
  return (model.value.buttons || []).find(b => b.id === id) || null;
});

function openButtonConfig(id: string) {
  editingButtonId.value = id;
  buttonDialogVisible.value = true;
}

function addAttitude() {
  if (!model.value.opinion) return;
  if (!model.value.opinion.attitudes) model.value.opinion.attitudes = [];
  model.value.opinion.attitudes.push({
    code: '',
    label: '',
    varKey: 'opinionAttitude',
    seatEffect: 'Agreed'
  });
}

function onVoteModelChange(on: string | number | boolean) {
  if (!model.value.opinion) return;
  const enabled = on === true || on === 'true' || on === 1;
  model.value.opinion.attitudeModel = enabled ? 'Vote' : 'Custom';
  model.value.opinion.showAttitude = true;
  if (enabled) {
    model.value.opinion.attitudes = [
      { code: 'Yes', label: '同意', varKey: 'opinionAttitude', seatEffect: 'Agreed' },
      { code: 'No', label: '不同意', varKey: 'opinionAttitude', seatEffect: 'Refused' },
      { code: 'None', label: '弃权', varKey: 'opinionAttitude', seatEffect: 'Abstain' }
    ];
  } else {
    // 关掉票签：清掉 Yes/No/None，避免误落成 Custom 态度
    model.value.opinion.attitudes = [
      { code: 'Agree', label: '同意', bindVerb: 'Approve', varKey: 'opinionAttitude', seatEffect: 'Agreed' },
      {
        code: 'Disagree',
        label: '不同意',
        bindVerb: 'Approve',
        varKey: 'opinionAttitude',
        seatEffect: 'Refused'
      }
    ];
  }
}

/** 一键：Collaborate + completeRate + Threshold + Vote + 启用 VoteSubmit */
function applyVoteTemplate() {
  if (!model.value.opinion) return;
  model.value.leaveJudgeType = 'Collaborate';
  try {
    const cur = model.value.leaveJudgeParams ? JSON.parse(model.value.leaveJudgeParams) : {};
    const next = {
      ...(cur && typeof cur === 'object' ? cur : {}),
      completeRate: cur?.completeRate ?? 0.6,
      vetoPolicy: 'Threshold'
    };
    model.value.leaveJudgeParams = JSON.stringify(next);
  } catch {
    model.value.leaveJudgeParams = JSON.stringify({ completeRate: 0.6, vetoPolicy: 'Threshold' });
  }
  onVoteModelChange(true);
  const buttons = model.value.buttons || [];
  const vote = buttons.find(b => String(b.id || '').toLowerCase() === 'votesubmit');
  if (vote) {
    vote.enable = true;
    vote.attitudeRequire = true;
  }
  const approve = buttons.find(b => String(b.id || '').toLowerCase() === 'approve');
  if (approve) {
    // 方案 B：主键 VoteSubmit，关掉 Approve（仍可手开）
    approve.enable = false;
    approve.attitudeRequire = true;
  }
  const reject = buttons.find(b => String(b.id || '').toLowerCase() === 'reject');
  if (reject) reject.enable = false;
}

const wallVerbOptions = computed(() => wallVerbOptionsFromButtons(model.value.buttons));

/** 空 wallVerbs 在 UI 上视为全选，便于编辑；写入时保留用户勾选结果 */
const opinionWallVerbsModel = computed({
  get: () => {
    const cur = model.value.opinion?.wallVerbs;
    if (Array.isArray(cur) && cur.length) return [...cur];
    return defaultWallVerbIds(model.value.buttons);
  },
  set: (ids: string[]) => {
    if (!model.value.opinion) return;
    model.value.opinion.wallVerbs = Array.isArray(ids) ? [...ids] : [];
  }
});

function onOpinionGroupKeyChange(key: string) {
  if (!model.value.opinion) return;
  if (!key) return;
  if (!model.value.opinion.wallVerbs?.length) {
    model.value.opinion.wallVerbs = defaultWallVerbIds(model.value.buttons);
  }
}

function applyButtonConfig(next: SailButtonSetting) {
  if (!model.value.buttons) model.value.buttons = [];
  const oldId = editingButtonId.value;
  let idx = oldId ? model.value.buttons.findIndex(b => b.id === oldId) : -1;
  if (idx < 0) idx = model.value.buttons.findIndex(b => b.id === next.id);
  if (idx < 0) {
    model.value.buttons.push(next);
  } else {
    model.value.buttons[idx] = { ...model.value.buttons[idx], ...next, id: next.id };
  }
  if (oldId && oldId !== next.id) {
    model.value.buttons = model.value.buttons.filter(
      (b, i) => i === idx || b.id !== oldId
    );
  }
  editingButtonId.value = next.id;
}

function removeButton(id: string) {
  model.value.buttons = (model.value.buttons || []).filter(b => b.id !== id);
}

function addFieldPerm() {
  model.value.policy.fieldsPermission.push({
    field: '',
    title: '',
    permission: 'readonly'
  });
}

function addAction() {
  model.value.actions.push({
    fireType: '2',
    methodType: '1',
    subMethodType: '2',
    argus: '',
    expression: ''
  });
}
</script>

<style scoped>
.sf-node-config {
  --sf-nc-accent: #2f6fed;
  --sf-nc-title: #1a3a6b;
  --sf-nc-bg: #eef2f6;
  --sf-nc-card: #ffffff;
  --navbody-pad: 10px 12px 12px;
  height: min(72vh, 760px);
  max-height: min(72vh, 760px);
  overflow: hidden;
  padding: 0;
  background: var(--sf-nc-bg);
  box-sizing: border-box;
  display: flex;
  flex-direction: column;
  min-height: 0;
}
.sf-node-config__nav {
  flex: 1 1 auto;
  min-height: 0;
  width: 100%;
}
.sf-node-config__nav :deep(.navbodyy) {
  background: var(--sf-nc-bg);
}
.sf-node-config__form {
  display: flex;
  flex-direction: column;
  gap: 10px;
}
.sf-node-config :deep(.el-form-item) {
  margin-bottom: 12px;
}
.sf-node-config :deep(.el-form-item:last-child) {
  margin-bottom: 0;
}
.sf-node-config :deep(.el-form-item__label) {
  line-height: 1.35;
  white-space: normal;
  height: auto;
  align-items: flex-start;
  padding-top: 8px;
}
.sf-node-config :deep(.el-form-item__content) {
  min-width: 0;
}
.sf-node-config__card {
  --sf-nc-card-bg: #ffffff;
  --sf-nc-card-border: rgba(15, 35, 70, 0.06);
  --sf-nc-card-accent: var(--sf-nc-accent);
  --sf-nc-card-title: var(--sf-nc-title);
  --el-card-padding: 12px 14px 14px;
  border: 1px solid var(--sf-nc-card-border);
  border-radius: 6px;
  background: var(--sf-nc-card-bg);
  box-shadow: 0 1px 2px rgba(15, 35, 70, 0.04);
}
/* 基础元数据：淡蓝 */
.sf-node-config__card--meta {
  --sf-nc-card-bg: #f3f7fc;
  --sf-nc-card-border: rgba(47, 111, 237, 0.12);
  --sf-nc-card-accent: #3b82f6;
  --sf-nc-card-title: #1e3a5f;
}
/* 审批类型：天蓝略深 */
.sf-node-config__card--approve {
  --sf-nc-card-bg: #eef6ff;
  --sf-nc-card-border: rgba(37, 99, 235, 0.14);
  --sf-nc-card-accent: #2563eb;
  --sf-nc-card-title: #1e40af;
}
/* 待办人 / 选人 / 会签：淡绿 */
.sf-node-config__card--assignee {
  --sf-nc-card-bg: #f1faf4;
  --sf-nc-card-border: rgba(22, 163, 74, 0.14);
  --sf-nc-card-accent: #16a34a;
  --sf-nc-card-title: #14532d;
}
/* 表单 / 按钮 / 字段权限：淡青 */
.sf-node-config__card--form {
  --sf-nc-card-bg: #f0fafb;
  --sf-nc-card-border: rgba(8, 145, 178, 0.14);
  --sf-nc-card-accent: #0891b2;
  --sf-nc-card-title: #155e75;
}
/* 拒绝 / 退回 / 空人 / 超时等策略：淡橙 */
.sf-node-config__card--policy {
  --sf-nc-card-bg: #fff8f1;
  --sf-nc-card-border: rgba(234, 88, 12, 0.14);
  --sf-nc-card-accent: #ea580c;
  --sf-nc-card-title: #9a3412;
}
/* 通知 / 节点动作：淡紫 */
.sf-node-config__card--notify {
  --sf-nc-card-bg: #f7f3ff;
  --sf-nc-card-border: rgba(124, 58, 237, 0.12);
  --sf-nc-card-accent: #7c3aed;
  --sf-nc-card-title: #5b21b6;
}
.sf-node-config__card :deep(.el-card__header) {
  display: flex;
  align-items: center;
  min-height: 0;
  padding: 10px 14px 6px;
  border-bottom: none;
  background: transparent;
}
.sf-node-config__card :deep(.el-card__body) {
  padding: 4px 14px 12px;
}
.sf-node-config__h {
  position: relative;
  display: inline-flex;
  align-items: center;
  padding-left: 10px;
  font-weight: 600;
  font-size: 14px;
  line-height: 1.3;
  color: var(--sf-nc-card-title);
}
.sf-node-config__h::before {
  content: '';
  position: absolute;
  left: 0;
  top: 50%;
  width: 3px;
  height: 14px;
  border-radius: 2px;
  background: var(--sf-nc-card-accent);
  transform: translateY(-50%);
}
.sf-node-config__card-hd {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  width: 100%;
  min-height: 0;
}
.sf-node-config__col {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: 6px;
}
.sf-node-config__inline {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
}
.sf-node-config__action {
  padding: 8px 0;
  border-bottom: 1px solid var(--el-border-color-lighter);
}
.sf-node-config .mt {
  margin-top: 10px;
}
.sf-node-config__hint {
  margin-top: 8px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
  line-height: 1.5;
}
.sf-node-config__attitudes {
  width: 100%;
}
.sf-node-config__attitude-row {
  display: grid;
  grid-template-columns: 0.8fr 0.8fr 0.8fr 1.4fr auto;
  gap: 6px;
  align-items: center;
  margin-bottom: 6px;
}
.sf-nc-label-tip {
  display: inline-flex;
  align-items: center;
  gap: 4px;
}
.sf-nc-tip-icon {
  color: var(--el-color-warning);
  cursor: help;
  font-size: 14px;
}
</style>
