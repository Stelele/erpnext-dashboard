<template>
    <UPopover v-model:open="open">
        <UButton
            color="neutral"
            variant="subtle"
            icon="i-lucide-calendar"
            class="w-full justify-start"
            :disabled="disabled"
        >
            {{ display }}
        </UButton>
        <template #content>
            <UCalendar v-model="calendarValue" :max-value="maxValue" class="p-2" />
        </template>
    </UPopover>
</template>

<script setup lang="ts">
import { computed, markRaw, ref } from "vue";
import moment from "moment";
import { parseDate, type CalendarDate } from "@internationalized/date";

/** A YYYY-MM-DD date picked with the app's calendar popover, as PurchaseForm and ExpenseForm do. */
const model = defineModel<string>({ required: true });
const props = defineProps<{ max?: string; disabled?: boolean }>();

const open = ref(false);

const calendarValue = computed<CalendarDate | undefined>({
    get: () => parsed(model.value),
    set: (value) => {
        if (!value) return;
        model.value = value.toString();
        open.value = false;
    },
});

const maxValue = computed(() => parsed(props.max));
const display = computed(() => (parsed(model.value) ? moment(model.value).format("DD MMM YYYY") : "Pick a date"));

/** A malformed date shows as unpicked instead of throwing while the form renders. */
function parsed(iso: string | undefined): CalendarDate | undefined {
    if (!iso) return undefined;
    try {
        return markRaw(parseDate(iso));
    } catch {
        return undefined;
    }
}
</script>
