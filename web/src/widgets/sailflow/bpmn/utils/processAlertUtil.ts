import { ensureChildExtension, getBo, getExtension, removeChildExtension, type ModdleEl } from './sfExtension';

export const PROCESS_ALERT = 'sf:ProcessAlert';

export type ProcessAlertRemindMode = 'none' | 'fixed';

export type ProcessAlertModel = {
  remindMode: ProcessAlertRemindMode;
  fixedHours: number;
  warnEnable: boolean;
  warnHours: number;
  overdueEnable: boolean;
  overdueHours: number;
  lifecycleEnable: boolean;
  idleDays: number;
  notifyStarterOnEnd: boolean;
};

export const DEFAULT_PROCESS_ALERT: ProcessAlertModel = {
  remindMode: 'none',
  fixedHours: 8,
  warnEnable: false,
  warnHours: 24,
  overdueEnable: false,
  overdueHours: 48,
  lifecycleEnable: false,
  idleDays: 30,
  notifyStarterOnEnd: false
};

function isTrue(raw: unknown): boolean {
  const s = String(raw ?? '').trim();
  return s === 'true' || s === '1' || s.toLowerCase() === 'yes';
}

function num(raw: unknown, fallback: number): number {
  const n = Number(raw);
  return Number.isFinite(n) && n > 0 ? n : fallback;
}

export function readProcessAlert(processBo: ModdleEl | undefined): ProcessAlertModel {
  const ext =
    processBo
      ? getExtension(processBo, PROCESS_ALERT) || getExtension(processBo, 'sf:processAlert')
      : undefined;
  if (!ext) return { ...DEFAULT_PROCESS_ALERT };
  const mode = String(ext.remindMode ?? ext.get?.('remindMode') ?? 'none').trim().toLowerCase();
  return {
    remindMode: mode === 'fixed' ? 'fixed' : 'none',
    fixedHours: num(ext.fixedHours ?? ext.get?.('fixedHours'), DEFAULT_PROCESS_ALERT.fixedHours),
    warnEnable: isTrue(ext.warnEnable ?? ext.get?.('warnEnable')),
    warnHours: num(ext.warnHours ?? ext.get?.('warnHours'), DEFAULT_PROCESS_ALERT.warnHours),
    overdueEnable: isTrue(ext.overdueEnable ?? ext.get?.('overdueEnable')),
    overdueHours: num(ext.overdueHours ?? ext.get?.('overdueHours'), DEFAULT_PROCESS_ALERT.overdueHours),
    lifecycleEnable: isTrue(ext.lifecycleEnable ?? ext.get?.('lifecycleEnable')),
    idleDays: num(ext.idleDays ?? ext.get?.('idleDays'), DEFAULT_PROCESS_ALERT.idleDays),
    notifyStarterOnEnd: isTrue(ext.notifyStarterOnEnd ?? ext.get?.('notifyStarterOnEnd'))
  };
}

function isDefaultOff(model: ProcessAlertModel): boolean {
  return (
    model.remindMode === 'none' &&
    !model.warnEnable &&
    !model.overdueEnable &&
    !model.lifecycleEnable &&
    !model.notifyStarterOnEnd
  );
}

export function writeProcessAlert(
  processEl: unknown,
  modeling: { updateProperties: (el: unknown, props: object) => void },
  moddle: { create: (type: string, props?: object) => ModdleEl },
  model: ProcessAlertModel
) {
  const bo = getBo(processEl);
  if (isDefaultOff(model)) {
    removeChildExtension(bo, PROCESS_ALERT);
    removeChildExtension(bo, 'sf:processAlert');
    modeling.updateProperties(processEl, { extensionElements: bo.extensionElements });
    return;
  }
  const ext = ensureChildExtension(bo, PROCESS_ALERT, moddle);
  const next = {
    remindMode: model.remindMode === 'fixed' ? 'fixed' : 'none',
    fixedHours: String(Math.max(1, Math.floor(model.fixedHours || DEFAULT_PROCESS_ALERT.fixedHours))),
    warnEnable: model.warnEnable ? 'true' : 'false',
    warnHours: String(Math.max(1, Math.floor(model.warnHours || DEFAULT_PROCESS_ALERT.warnHours))),
    overdueEnable: model.overdueEnable ? 'true' : 'false',
    overdueHours: String(
      Math.max(1, Math.floor(model.overdueHours || DEFAULT_PROCESS_ALERT.overdueHours))
    ),
    lifecycleEnable: model.lifecycleEnable ? 'true' : 'false',
    idleDays: String(Math.max(1, Math.floor(model.idleDays || DEFAULT_PROCESS_ALERT.idleDays))),
    notifyStarterOnEnd: model.notifyStarterOnEnd ? 'true' : 'false'
  };
  Object.assign(ext, next);
  for (const [k, v] of Object.entries(next)) ext.set?.(k, v);
  modeling.updateProperties(processEl, { extensionElements: bo.extensionElements });
}

/** 保存前校验；返回错误文案，通过则 null */
export function validateProcessAlert(model: ProcessAlertModel): string | null {
  if (model.remindMode === 'fixed' && !(model.fixedHours > 0)) {
    return '固定提醒须填写大于 0 的小时数';
  }
  if (model.warnEnable && !(model.warnHours > 0)) return '预警小时数须大于 0';
  if (model.overdueEnable && !(model.overdueHours > 0)) return '超期小时数须大于 0';
  if (model.warnEnable && model.overdueEnable && model.warnHours >= model.overdueHours) {
    return '预警小时须小于超期小时';
  }
  if (model.lifecycleEnable && !(model.idleDays > 0)) return '空闲天数须大于 0';
  return null;
}
