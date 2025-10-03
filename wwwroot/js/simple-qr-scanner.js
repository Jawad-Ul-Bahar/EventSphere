class SimpleQRScanner {
    constructor() {
        this.video = document.getElementById('cameraVideo');
        this.canvas = document.getElementById('qrCanvas');
        this.canvasContext = this.canvas.getContext('2d');
        this.cameraPlaceholder = document.getElementById('cameraPlaceholder');
        this.startScanBtn = document.getElementById('startScanBtn');
        this.stopScanBtn = document.getElementById('stopScanBtn');
        this.statusMessage = document.getElementById('statusMessage');
        this.resultDisplay = document.getElementById('resultDisplay');
        this.resultContent = document.getElementById('resultContent');

        this.stream = null;
        this.scanning = false;
        this.scanInterval = null;

        this.init();
    }

    init() {
        this.startScanBtn.addEventListener('click', () => this.startScanning());
        this.stopScanBtn.addEventListener('click', () => this.stopScanning());

        if (!this.checkBrowserSupport()) {
            return;
        }

        this.updateStatus('Ready to scan');
    }

    checkBrowserSupport() {
        if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) {
            this.showError('Camera not supported on this browser. Please use a modern browser like Chrome, Firefox, or Safari.');
            this.startScanBtn.disabled = true;
            return false;
        }

        if (!this.canvas || !this.canvasContext) {
            this.showError('Canvas not supported on this browser.');
            this.startScanBtn.disabled = true;
            return false;
        }

        if (!window.fetch) {
            this.showError('This browser does not support required features. Please update your browser.');
            this.startScanBtn.disabled = true;
            return false;
        }

        if (location.protocol !== 'https:' && location.hostname !== 'localhost' && location.hostname !== '127.0.0.1') {
            this.showHttpsWarning();
        }

        return true;
    }

    showHttpsWarning() {
        this.resultDisplay.style.display = 'block';
        this.resultContent.innerHTML = `
            <div class="warning-message">
                <i class="fas fa-exclamation-triangle"></i>
                <h4>Security Notice</h4>
                <p>Camera access works best with HTTPS. Some browsers may restrict camera access on HTTP connections.</p>
                <div class="fallback-section">
                    <h5>Alternative: Manual Entry</h5>
                    <div class="manual-input">
                        <input type="text" id="manualQRInput" placeholder="Enter QR code data manually" class="form-control">
                        <button id="manualSubmitBtn" class="btn btn-secondary">Submit</button>
                    </div>
                </div>
            </div>
        `;

        setTimeout(() => {
            const manualSubmitBtn = document.getElementById('manualSubmitBtn');
            const manualQRInput = document.getElementById('manualQRInput');

            if (manualSubmitBtn && manualQRInput) {
                manualSubmitBtn.addEventListener('click', () => {
                    const qrData = manualQRInput.value.trim();
                    if (qrData) {
                        this.processQRCode(qrData);
                    } else {
                        this.showError('Please enter QR code data');
                    }
                });

                manualQRInput.addEventListener('keypress', (e) => {
                    if (e.key === 'Enter') {
                        manualSubmitBtn.click();
                    }
                });
            }
        }, 100);

        this.updateStatus('Camera access may be limited on HTTP connections');
    }

    async startScanning() {
        try {
            this.updateStatus('Requesting camera access...');

            const constraints = {
                video: {
                    facingMode: 'environment',
                    width: { ideal: 640 },
                    height: { ideal: 480 }
                }
            };

            this.stream = await navigator.mediaDevices.getUserMedia(constraints);

            // Set up video element
            this.video.srcObject = this.stream;
            this.video.style.display = 'block';
            this.cameraPlaceholder.style.display = 'none';

            // Wait for video to be ready
            await new Promise((resolve) => {
                this.video.onloadedmetadata = () => {
                    this.video.play();
                    resolve();
                };
            });

            this.scanning = true;
            this.startScanBtn.disabled = true;
            this.stopScanBtn.disabled = false;

            this.updateStatus('Scanning for QR codes...');

            // Start the scanning loop
            this.startScanLoop();

        } catch (error) {
            console.error('Error accessing camera:', error);
            this.showError('Failed to access camera. Please check permissions.');
        }
    }

    stopScanning() {
        this.scanning = false;
        this.startScanBtn.disabled = false;
        this.stopScanBtn.disabled = true;

        if (this.scanInterval) {
            clearInterval(this.scanInterval);
            this.scanInterval = null;
        }

        if (this.stream) {
            this.stream.getTracks().forEach(track => track.stop());
            this.stream = null;
        }

        this.video.style.display = 'none';
        this.cameraPlaceholder.style.display = 'block';
        this.updateStatus('Scanning stopped');
    }

    startScanLoop() {
        this.scanInterval = setInterval(() => {
            if (!this.scanning) return;

            this.scanForQRCode();
        }, 500); // Scan every 500ms
    }

    scanForQRCode() {
        if (!this.video.videoWidth || !this.video.videoHeight) return;

        // Set canvas size to match video
        this.canvas.width = this.video.videoWidth;
        this.canvas.height = this.video.videoHeight;

        // Draw current video frame to canvas
        this.canvasContext.drawImage(this.video, 0, 0);

        // Get image data for processing
        const imageData = this.canvasContext.getImageData(0, 0, this.canvas.width, this.canvas.height);

        // Simple QR code detection (this is a basic implementation)
        // In a real implementation, you'd use a proper QR code library
        const qrData = this.detectQRCode(imageData);

        if (qrData) {
            this.processQRCode(qrData);
        }
    }

    detectQRCode(imageData) {
        try {
            // Use jsQR library for proper QR code detection
            const code = jsQR(imageData.data, imageData.width, imageData.height);

            if (code) {
                console.log('QR Code detected:', code.data);
                return code.data;
            }

            return null;
        } catch (error) {
            console.error('Error detecting QR code:', error);
            return null;
        }
    }

    async processQRCode(qrData) {
        try {
            this.updateStatus('Processing QR code...');
            this.stopScanning(); // Stop scanning while processing

            // Send QR data to server
            const response = await fetch('/QRCode/ProcessQRCode', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/x-www-form-urlencoded',
                    'RequestVerificationToken': document.querySelector('input[name="__RequestVerificationToken"]')?.value
                },
                body: `qrData=${encodeURIComponent(qrData)}`
            });

            const result = await response.json();

            if (result.success) {
                this.showSuccess(result);
            } else {
                this.showError(result.message);
            }

        } catch (error) {
            console.error('Error processing QR code:', error);
            this.showError('Failed to process QR code');
        }
    }

    showSuccess(result) {
        this.resultDisplay.style.display = 'block';
        this.resultContent.innerHTML = `
            <div class="success-message">
                <i class="fas fa-check-circle"></i>
                <h4>Success!</h4>
                <p>${result.message}</p>
                <div class="result-details">
                    <p><strong>Student:</strong> ${result.studentName}</p>
                    <p><strong>Event:</strong> ${result.eventTitle}</p>
                </div>
            </div>
        `;
        this.updateStatus('QR code processed successfully');
    }

    showError(message) {
        this.resultDisplay.style.display = 'block';
        this.resultContent.innerHTML = `
            <div class="error-message">
                <i class="fas fa-exclamation-circle"></i>
                <h4>Error</h4>
                <p>${message}</p>
            </div>
        `;
        this.updateStatus('Error processing QR code');
    }

    updateStatus(message) {
        this.statusMessage.innerHTML = `<p>${message}</p>`;
    }
}

// Initialize scanner when page loads
document.addEventListener('DOMContentLoaded', () => {
    new SimpleQRScanner();
});
