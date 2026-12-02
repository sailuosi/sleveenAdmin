<template>
    <flexpan :flex="flex" :height="height">
        <template #header>
            <teleport :to="position" :disabled="!position" v-if="!hideToolbar">
                <div class="vc-top-toolbar">
                    <el-input
                        v-model="keyword"
                        clearable
                        placeholder="名称 / 编码"
                        style="width: 200px"
                        @keyup.enter="reload"
                        @clear="reload"
                    />
                    <el-button @click="reload" class="toolbar-action-btn">刷新</el-button>
                    <el-button
                        v-if="isPlatformAdmin"
                        @click="onBtnAddClick('PUBLIC')"
                        class="toolbar-action-btn toolbar-btn-add-yellow"
                    >
                        <SvgIcon name="fa fa-plus-circle" /> 新建公共表单
                    </el-button>
                    <el-button @click="onBtnAddClick('UNIT')" class="toolbar-action-btn toolbar-btn-add-yellow">
                        <SvgIcon name="fa fa-plus-circle" /> 新建单位表单
                    </el-button>
                </div>
            </teleport>
        </template>
        <template #default="p">
            <vclist :list="mlist" :total="total" :para="queryParams" @query="getlist" :height="p.height"
                :flex="flex" v-loading="loading" query :maxLine="1"
                v-model:queryConditions="queryRowCondtions" @update:focusRow="setFocusRow"
                :orderCol="true" :stripe="true" empty-text="暂无表单（可先 Probe/init-db）">
                <vccol field="op" caption="操作" width="120px" type="text" disabled align="center" headerAlign="center">
                    <template #default="cellp">
                        <el-link type="primary" @click="openEditor(field(cellp.row, 'FormId', 'formId'))" style="margin-right: 12px;">
                            <SvgIcon name="fa fa-pencil-square-o" :size="18" />
                        </el-link>
                        <el-link type="danger" @click="removeRow(cellp.row)">
                            <SvgIcon name="fa fa-trash-o" :size="18" />
                        </el-link>
                    </template>
                </vccol>
                <vccol field="icon" caption="ICON" width="70px" type="text" align="center" headerAlign="center">
                    <template #default>
                        <span class="sf-form-icon">📄</span>
                    </template>
                </vccol>
                <vccol field="FormName" caption="名称" min-width="160px" type="text" align="left" headerAlign="left">
                    <template #default="cellp">{{ field(cellp.row, 'FormName', 'formName') }}</template>
                </vccol>
                <vccol field="FormCode" caption="编码" min-width="120px" type="text" align="left" headerAlign="left">
                    <template #default="cellp">{{ field(cellp.row, 'FormCode', 'formCode') }}</template>
                </vccol>
                <vccol field="AuthType" caption="归属" width="100px" type="text" align="center" headerAlign="center">
                    <template #default="cellp">{{ field(cellp.row, 'AuthType', 'authType') || '待分配' }}</template>
                </vccol>
                <vccol field="CreatorName" caption="创建人" width="110px" type="text" align="left" headerAlign="left">
                    <template #default="cellp">
                        {{ field(cellp.row, 'CreatorName', 'creatorName') || field(cellp.row, 'Creator', 'creator') || '—' }}
                    </template>
                </vccol>
                <vccol field="Version" caption="版本" width="80px" type="text" align="center" headerAlign="center">
                    <template #default="cellp">{{ field(cellp.row, 'Version', 'version') || '1' }}</template>
                </vccol>
            </vclist>
            <SailFormEditDialog ref="editDialogRef" @saved="getlist" />
        </template>
    </flexpan>
</template>

<script setup>
import { ref, computed, onMounted, watch } from 'vue'
import { ElMessage } from 'element-plus'
import flexpan from "@/ui/common/flexpan.vue"
import vclist from "@/ui/common/vclist/vclist.vue"
import vccol from "@/ui/common/vclist/vccol.vue"
import useListEditor from "@/uiext/gene/hook/listeditor.js"
import { pickField } from '@sail/utils/sailResult'
import SailFormEditDialog from '@sail/components/designer/SailFormEditDialog.vue'

const props = defineProps({
    page: null, api: null, bus: null, height: null,
    hideToolbar: { type: Boolean, default: false },
    autoLoad: { type: Boolean, default: true },
    position: null, flex: { type: Boolean, default: false },
    pageSize: { type: Number, default: 30 },
    unitId: { type: String, default: null },
    isPlatformAdmin: { type: Boolean, default: false },
})

const listHolder = useListEditor()
const oidField = "FormId"
const loading = ref(false)
const mlist = ref([])
const total = ref(0)
const keyword = ref('')
const queryParams = ref({ pageSize: props.pageSize, pageNum: 1 })
const queryRowCondtions = ref([])
const editDialogRef = ref(null)
const createDefaults = ref({ authType: '', authId: '' })

const listpara = computed(() => ({
    pageSize: queryParams.value.pageSize,
    pageNum: queryParams.value.pageNum,
    page: queryParams.value.pageNum,
    keyword: keyword.value,
    unitId: props.unitId || undefined,
}))

function field(row, ...keys) {
    return pickField(row, ...keys) ?? ''
}

const getlist = () => {
    loading.value = true
    props.api.querySailFormlist(listpara.value).then((res) => {
        mlist.value = res.Items || res.records || res.Records || []
        total.value = res.Total ?? res.total ?? 0
        listHolder.init(mlist.value, oidField)
        loading.value = false
    }).catch((err) => {
        mlist.value = []
        total.value = 0
        ElMessage.error(err?.message || String(err))
        loading.value = false
    })
}

function reload() {
    queryParams.value.pageNum = 1
    getlist()
}

function onBtnAddClick(kind) {
    createDefaults.value = {
        authType: kind || 'PUBLIC',
        authId: kind === 'UNIT' ? (props.unitId || '') : ''
    }
    editDialogRef.value?.open({
        authType: createDefaults.value.authType,
        authId: createDefaults.value.authId
    })
}

function openEditor(id) {
    editDialogRef.value?.open(id ? { formId: String(id) } : undefined)
}

const removeRow = (row) => {
    const name = field(row, 'FormName', 'formName')
    alertIsOK(`确认删除表单 ${name}？`, (e) => {
        if (e === "yes") {
            props.api.removeSailForm(row).then((data) => {
                if ((data?.Status ?? data?.status) === -1) {
                    ElMessage.error(data?.Message || data?.message || '删除失败')
                    return
                }
                getlist()
                ElMessage.success('已删除')
            }).catch((err) => {
                ElMessage.error(err?.message || String(err))
            })
        }
    }, "删除表单")
}

function setFocusRow() {}

watch(() => props.unitId, () => reload())

onMounted(() => {
    if (props.autoLoad) getlist()
})
</script>

<style lang="css" scoped>
.vc-top-toolbar {
    display: flex;
    gap: 8px;
    align-items: center;
    flex-wrap: wrap;
}
.vc-top-toolbar .toolbar-action-btn {
    height: 32px; padding: 0 12px; border-radius: 3px; font-size: 14px; font-weight: 500;
}
.toolbar-btn-add-yellow {
    --el-button-text-color: #fff; --el-button-bg-color: #FEB75B; --el-button-border-color: #FEB75B;
}
.sf-form-icon { font-size: 16px; }
</style>
