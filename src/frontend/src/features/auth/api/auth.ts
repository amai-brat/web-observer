
import { api } from '../../../shared/api/axios'

import type {
  SignInRequest,
  SignInResponse,
  SignUpRequest,
} from '../model/types'

export const authApi = {
  signup: async (data: SignUpRequest): Promise<void> => {
    await api.post('/api/v1/auth/signup', data)
  },

  signin: async (
    data: SignInRequest,
  ): Promise<SignInResponse> => {
    const response = await api.post<SignInResponse>(
      '/api/v1/auth/signin',
      data,
    )

    return response.data
  },
}
