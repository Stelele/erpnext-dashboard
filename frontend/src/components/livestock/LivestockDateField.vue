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
    get: () => (model.value ? markRaw(parseDate(model.value)) : undefined),
    set: (value) => {
        if (!value) return;
        model.value = value.toString();
        open.value = false;
    },
});

const maxValue = computed(() => (props.max ? markRaw(parseDate(props.max)) : undefined));
const display = computed(() => (model.value ? moment(model.value).format("DD MMM YYYY") : "Pick a date"));
</script>
