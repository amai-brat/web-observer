
import { Navigate, Outlet } from 'react-router-dom'
import { useAuthStore } from '../../features/auth/model/store'

export default function ProtectedRoute() {
  const accessToken = useAuthStore((state) => state.accessToken)

  if (!accessToken) {
    return <Navigate to="/signin" replace />
  }

  return <Outlet />
}
