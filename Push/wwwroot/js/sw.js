self.addEventListener('push', function(event) {
    console.log('Push event received:', event);
    
    if (event.data) {
        try {
            const payload = event.data.json();
            console.log('Payload:', payload);
            
            const options = {
                body: payload.message,
                icon: '', 
                vibrate: [100, 50, 100],
                data: { dateOfArrival: Date.now() }
            };

            event.waitUntil(
                self.registration.showNotification(payload.title, options)
            );
        } catch (error) {
            console.error('Error processing push event:', error);
        }
    } else {
        console.warn('Push event received but no data');
    }
});