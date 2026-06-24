
let currentUserId = null;

async function registerUser() {
    const name = document.getElementById('username').value;


    const email = document.getElementById('useremail').value;

    if (!name || !email) {


        alert('Please fill in all fields');
        return;
    }

    const res = await fetch('/api/users', {



        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ name, email })
    });

    if (res.ok) {


        const user = await res.json();
        currentUserId = user.id;



        document.getElementById('userStatus').innerText = `Your local user id = ${currentUserId}`;
        document.getElementById('subBtn').disabled = false;
    } else {
        const error = await res.text();
        alert(`Registration error: ${error}`);
    }
}

async function subscribeToPush() {
    try {
        if (!navigator.serviceWorker) {
            alert('Service Workers are not supported in this browser');
            return;
        }

        const register = await navigator.serviceWorker.register('/js/sw.js');


        console.log('Service Worker registered:', register);

        const vapidRes = await fetch('/api/push/vapid-public-key');
        const { publicKey } = await vapidRes.json();


        console.log('VAPID Public Key received');

        const subscription = await register.pushManager.subscribe({

            userVisibleOnly: true,
            applicationServerKey: urlBase64ToUint8Array(publicKey)
        });

        console.log('Push Manager subscription created:', subscription);




        const res = await fetch('/api/push/subscribe', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
                userId: currentUserId,
                endpoint: subscription.endpoint,
                p256dh: arrayBufferToBase64(subscription.getKey('p256dh')),
                auth: arrayBufferToBase64(subscription.getKey('auth'))
            })
        });

        if (res.ok) {
            alert('Successfully subscribed to push notifications!');
            console.log('Subscription saved to database');
        } else {

            const error = await res.text();

            alert(`Subscription error: ${error}`);
        }
    } catch (error) {


        console.error('Error during subscription:', error);


        alert(`Error: ${error.message}`);
    }
}

async function sendTestPush() {



    if (!currentUserId) {
        alert('Please register first');
        return;
    }

    try {
        const title = document.getElementById('pushTitle').value;


        const message = document.getElementById('pushMsg').value;



        if (!title || !message) {
            alert('Please fill in title and message');
            return;
        }

        const res = await fetch(`/api/push/send/${currentUserId}`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ title, message })
        });

        const text = await res.text();


        console.log('Response status:', res.status);
        console.log('Response body:', text);

        if (res.ok) {
            alert(`Success: ${text}`);
        } else {
            alert(`Error: ${text}`);
        }
    } catch (error) {
        console.error('Error sending push:', error);
        alert(`Error: ${error.message}`);
    }
}

async function sendBroadcast() {
    try {
        const title = document.getElementById('pushTitle').value;

        const message = document.getElementById('pushMsg').value;

        if (!title || !message) {

            alert('Please fill in title and message');
            return;
        }




        const res = await fetch('/api/push/broadcast', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ title, message })
        });

        const text = await res.text();


        console.log('Broadcast response status:', res.status);

        console.log('Broadcast response body:', text);

        if (res.ok) {



            alert(`Success: ${text}`);
        } else {

            alert(`Error: ${text}`);
        }
    } catch (error) {

        console.error('Error sending broadcast:', error);
        alert(`Error: ${error.message}`);
    }
}



function urlBase64ToUint8Array(base64String) {
    const padding = '='.repeat((4 - base64String.length % 4) % 4);


    const base64 = (base64String + padding)
        .replace(/\-/g, '+')
        .replace(/_/g, '/');

    const rawData = window.atob(base64);



    const outputArray = new Uint8Array(rawData.length);

    for (let i = 0; i < rawData.length; ++i) {
        outputArray[i] = rawData.charCodeAt(i);
    }


    return outputArray;
}




function arrayBufferToBase64(buffer) {


    const bytes = new Uint8Array(buffer);
    let binary = '';


    for (let i = 0; i < bytes.byteLength; i++) {
        binary += String.fromCharCode(bytes[i]);
    }
    return window.btoa(binary);
}
