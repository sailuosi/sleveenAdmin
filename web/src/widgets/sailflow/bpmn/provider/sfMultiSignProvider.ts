import { isTextFieldEntryEdited, SelectEntry } from '@bpmn-io/properties-panel';
import { useService } from 'bpmn-js-properties-panel';
import { is } from 'bpmn-js/lib/util/ModelUtil';
import { createElement, type ComponentChildren } from 'preact';
import { ensureChildExtension, getBo, removeChildExtension } from '../utils/sfExtension';

type Modeling = { updateProperties: (el: unknown, props: object) => void };
type Moddle = { create: (type: string, props?: object) => any };

const MERGE_OPTIONS = [
  { label: '并行（扁平，不写会签容器）', value: '0' },
  { label: '串行（SignTogether Sequence）', value: '1' }
];

function MergeField(props: { element: unknown; id: string }) {
  const { element, id } = props;
  const modeling = useService('modeling') as Modeling;
  const moddle = useService('moddle') as Moddle;
  const debounce = useService('debounceInput');

  const getValue = () => {
    const bo = getBo(element);
    const ext = bo.extensionElements
      ? (bo.extensionElements.values || []).find((e: any) => e.$instanceOf?.('sf:MultiSignDetail'))
      : undefined;
    const raw = String(ext?.mergeType ?? '');
    if (raw === '1' || raw === 'Sequence') return '1';
    return '0';
  };

  const setValue = (value: string) => {
    const bo = getBo(element);
    if (value !== '1') {
      removeChildExtension(bo, 'sf:MultiSignDetail');
      return modeling.updateProperties(element, { extensionElements: bo.extensionElements });
    }
    const ext = ensureChildExtension(bo, 'sf:MultiSignDetail', moddle);
    ext.complexType = 'SignTogether';
    ext.mergeType = 'Sequence';
    delete ext.compareType;
    delete ext.completeOrder;
    return modeling.updateProperties(element, { extensionElements: bo.extensionElements });
  };

  return createElement(SelectEntry as never, {
    id,
    element,
    label: '会签串并行',
    getValue,
    setValue,
    getOptions: () => MERGE_OPTIONS,
    debounce
  }) as ComponentChildren;
}

const mergeEntry = (element: unknown) => ({
  id: 'sf-ms-merge',
  element,
  component: MergeField,
  isEdited: isTextFieldEntryEdited
});

const LOW_PRIORITY = 500;

function SfMultiSignPropertiesProvider(this: { getGroups: Function }, propertiesPanel: { registerProvider: Function }) {
  this.getGroups = function (element: unknown) {
    return function (groups: object[]) {
      if (is(element, 'bpmn:Task') || is(element, 'bpmn:UserTask')) {
        groups.push({
          id: 'sf-multisign',
          label: '会签拓扑',
          entries: [mergeEntry(element)]
        });
      }
      return groups;
    };
  };
  propertiesPanel.registerProvider(LOW_PRIORITY, this);
}

SfMultiSignPropertiesProvider.$inject = ['propertiesPanel', 'translate'];

export const SfMultiSignPropertiesProviderModule = {
  __init__: ['sfMultiSignPropertiesProvider'],
  sfMultiSignPropertiesProvider: ['type', SfMultiSignPropertiesProvider]
};
