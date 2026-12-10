
import { BrowserRouter, Routes, Route } from 'react-router-dom'

import Layout from '../layout'
import ProtectedRoute from './ProtectedRoute'
import GuestRoute from './GuestRoute'

import MainPage from '../../pages/main'
import HomePage from '../../pages/home/index'
import SignupPage from '../../pages/signup/index'
import SigninPage from '../../pages/signin/index'
import TrackedResourcePage from '../../pages/tracked-resource/index'
export function AppRouter() {
  return (
    <BrowserRouter>
      <Routes>
        <Route element={<Layout />}>
          {/* Публичные страницы */}
          <Route path="/" element={<MainPage />} />

          {/* Только для неавторизованных */}
          <Route element={<GuestRoute />}>
            <Route path="/signup" element={<SignupPage />} />
            <Route path="/signin" element={<SigninPage />} />
          </Route>

          {/* Только для авторизованных */}
          <Route element={<ProtectedRoute />}>
            <Route path="/home" element={<HomePage />} />
            <Route
              path="/tracked-resource/:id"
              element={<TrackedResourcePage />}
            />
          </Route>
        </Route>
      </Routes>
    </BrowserRouter>
  )
}
