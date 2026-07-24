import { configureStore } from '@reduxjs/toolkit'
import { splitApi } from '@/features/split/splitApi'

export const store = configureStore({
  reducer: {
    [splitApi.reducerPath]: splitApi.reducer,
  },
  middleware: (getDefaultMiddleware) => getDefaultMiddleware().concat(splitApi.middleware),
})

export type RootState = ReturnType<typeof store.getState>
export type AppDispatch = typeof store.dispatch
