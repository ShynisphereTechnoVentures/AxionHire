window.axiRazorpayTest = {
    open: async function (order) {
        if (!order.testMode || !order.keyId.startsWith('rzp_test_')) throw new Error('Test keys required');
        if (!window.Razorpay) {
            await new Promise((resolve, reject) => {
                const script = document.createElement('script');
                script.src = 'https://checkout.razorpay.com/v1/checkout.js';
                script.onload = resolve;
                script.onerror = () => { script.remove(); reject(new Error('Checkout unavailable')); };
                document.head.appendChild(script);
            });
        }
        return new Promise((resolve, reject) => {
            const checkout = new Razorpay({
                key: order.keyId, order_id: order.orderId, amount: order.amount, currency: order.currency,
                name: 'AxiCore · TEST', description: order.planName + ' · No paid access granted',
                handler: resolve, modal: { ondismiss: () => resolve(null) }
            });
            checkout.on('payment.failed', () => { checkout.close(); reject(new Error('Test payment failed')); });
            checkout.open();
        });
    }
};
