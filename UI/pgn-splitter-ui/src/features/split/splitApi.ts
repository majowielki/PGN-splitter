import { createApi, fetchBaseQuery } from '@reduxjs/toolkit/query/react'
import { config, ENDPOINTS } from '@/shared/config'
import type { ApiResponse } from '@/types/apiResponse'
import type { SplitRequest, SplitResult } from '@/types/split'

export const splitApi = createApi({
  reducerPath: 'splitApi',
  baseQuery: fetchBaseQuery({ baseUrl: config.apiUrl }),
  endpoints: (builder) => ({
    splitPgn: builder.mutation<ApiResponse<SplitResult>, SplitRequest>({
      query: (body) => ({
        url: ENDPOINTS.split,
        method: 'POST',
        body,
      }),
    }),
  }),
})

export const { useSplitPgnMutation } = splitApi
