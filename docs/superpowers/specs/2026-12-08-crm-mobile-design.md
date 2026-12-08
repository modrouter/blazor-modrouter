# iPhone version of the sample CRM

## Intent

A version of the sample CRM that looks and feels like a native iPhone app (Apple HIG), showing that ModRouter's live
transitions carry a phone app. In `samples/CrmMobile`, linked from the docs.

## Goals

- iOS push and pop with swipe-back, from `ModRouterOptions.Transitions` (the `ios` preset); sheets from an app preset.
- Tab bar (Home, Accounts, Contacts, Settings), large titles, grouped lists, search, segmented controls, action sheet.
- Safe areas, light and dark, reduced motion, Add to Home Screen. A desktop browser shows it in a phone frame.
- Published at `/crm-mobile/` next to `/crm/`, with a smoke check.

## Non-goals

No teaching guide or address bar, no change to the library, no UI library. SF Pro is used only where the device has it,
and icons are the sample's own.

## Approaches

1. **Own app that links the CRM's data, guards and loaders (picked).** One source for behavior, a UI written for a phone.
2. A responsive skin on `samples/Crm`: the guide, browser frame and tables fight the native feel.
3. A full copy: guards and loaders drift apart.

## Calls

- Each tab keeps its own stack of screens. Browser history is one list, so a tab switch replaces the entry, and Back goes
  through history only when the entry behind is the screen below in the stack.
- Edit and sign-in are sheets.
- Safari's own edge swipe cannot be checked here.
