
import { useMutation } from '@tanstack/react-query'
import { authApi } from '../api/auth'
import { useAuthStore } from './store'

import type {
  SignInRequest,
  SignUpRequest,
} from './types'

export function useSignup() {
  return useMutation({
    mutationFn: (data: SignUpRequest) => authApi.signup(data),
  })
}

export function useSignin() {
  const setAccessToken = useAuthStore(
    (state) => state.setAccessToken,
  )

  return useMutation({
    mutationFn: (data: SignInRequest) => authApi.signin(data),

    onSuccess: (response) => {
      setAccessToken(response.accessToken)
    },
  })
}
