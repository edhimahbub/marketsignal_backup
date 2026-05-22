import { Children, cloneElement, isValidElement, useMemo, useState } from 'react'
import Sidebar from '../components/Sidebar'
import Topbar from '../components/Topbar'

function DashboardLayout({ children }) {
  const [activeSection, setActiveSection] = useState('dashboard-overview')
  const [globalSearch, setGlobalSearch] = useState('')

  const enhancedChildren = useMemo(
    () => Children.map(children, (child) => (
      isValidElement(child)
        ? cloneElement(child, {
          activeSection,
          globalSearch,
          onSectionChange: setActiveSection,
          onGlobalSearchChange: setGlobalSearch,
        })
        : child
    )),
    [children, activeSection, globalSearch],
  )

  return (
    <div className="dashboard-shell">
      <Sidebar activeSection={activeSection} onSectionChange={setActiveSection} />
      <div className="dashboard-main">
        <Topbar
          activeSection={activeSection}
          globalSearch={globalSearch}
          onGlobalSearchChange={setGlobalSearch}
        />
        <main className="dashboard-content">{enhancedChildren}</main>
      </div>
    </div>
  )
}

export default DashboardLayout
