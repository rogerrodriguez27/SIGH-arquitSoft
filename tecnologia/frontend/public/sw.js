// Service Worker del SIGH (ADR-013): muestra los avisos push y abre su enlace. No guarda datos en caché.
self.addEventListener('install', () => self.skipWaiting());
self.addEventListener('activate', (evento) => evento.waitUntil(self.clients.claim()));

self.addEventListener('push', (evento) => {
  let aviso = {};
  try {
    aviso = evento.data?.json() ?? {};
  } catch {
    // Un contenido ilegible igual debe mostrar un aviso: el navegador lo exige (userVisibleOnly).
  }
  evento.waitUntil(
    self.registration.showNotification(aviso.titulo ?? 'SIGH', {
      body: aviso.cuerpo ?? 'Tiene un nuevo aviso',
      icon: '/icono-192.png',
      data: { enlace: aviso.enlace ?? '/notificaciones' },
    }),
  );
});

self.addEventListener('notificationclick', (evento) => {
  evento.notification.close();
  const url = new URL(evento.notification.data.enlace, self.location.origin);
  // Solo se abren páginas del propio SIGH.
  const destino = url.origin === self.location.origin ? url.href : self.location.origin;
  evento.waitUntil(
    self.clients.matchAll({ type: 'window', includeUncontrolled: true }).then((ventanas) => {
      const abierta = ventanas[0];
      return abierta ? abierta.navigate(destino).then((v) => v?.focus()) : self.clients.openWindow(destino);
    }),
  );
});
