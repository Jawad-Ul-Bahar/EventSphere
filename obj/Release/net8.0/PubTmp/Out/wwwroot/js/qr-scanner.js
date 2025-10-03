/**
 * Simple QR Code Scanner using QuaggaJS
 * A lightweight, reliable QR code scanner
 */

class QRScanner {
    constructor() {
        this.isScanning = false;
        this.stream = null;
        this.scanInterval = null;
        this.video = null;
        this.canvas = null;
        this.context = null;
        this.zxing = null;
        
        this.init();
    }

    async init() {
        this.video = document.getElementById('video');
        this.canvas = document.getElementById('canvas');
        
        if (this.canvas) {
            this.context = this.canvas.getContext('2d');
        }

        // Load ZXing library
        await this.loadZXingLibrary();
        
        // Setup event listeners
        this.setupEventListeners();
    }

    async loadZXingLibrary() {
        return new Promise((resolve, reject) => {
            if (window.ZXing) {
                this.zxing = window.ZXing;
                resolve();
                return;
            }

            const script = document.createElement('script');
            script.src = 'https://unpkg.com/@zxing/library@latest/umd/index.min.js';
            script.onload = () => {
                this.zxing = window.ZXing;
                console.log('ZXing library loaded successfully');
                resolve();
            };
            script.onerror = () => {
                console.error('Failed to load ZXing library');
                reject(new Error('Failed to load ZXing library'));
            };
            document.head.appendChild(script);
        });
    }

    setupEventListeners() {
        const startBtn = document.getElementById('start-camera');
        const stopBtn = document.getElementById('stop-camera');

        if (startBtn) {
            startBtn.addEventListener('click', () => this.startScanning());
        }

        if (stopBtn) {
            stopBtn.addEventListener('click', () => this.stopScanning());
        }

        // Cleanup on page unload
        window.addEventListener('beforeunload', () => {
            this.stopScanning();
        });
    }

    async startScanning() {
        if (this.isScanning) {
            console.log('Scanner is already running');
            return;
        }

        try {
            // Get camera stream
            this.stream = await navigator.mediaDevices.getUserMedia({
                video: {
                    facingMode: 'environment', // Use back camera
                    width: { ideal: 1280 },
                    height: { ideal: 720 }
                }
            });

            // Set video source
            this.video.srcObject = this.stream;
            this.video.style.display = 'block';

            // Wait for video to load
            this.video.onloadedmetadata = () => {
                this.video.play().then(() => {
                    console.log('Video started playing');
                    this.showScannerOverlay();
                    this.startQRDetection();
                    this.updateUI(true);
                }).catch(err => {
                    console.error('Error playing video:', err);
                    this.showError('Error starting camera: ' + err.message);
                });
            };

        } catch (error) {
            console.error('Error accessing camera:', error);
            this.showError('Camera access denied or not available: ' + error.message);
        }
    }

    startQRDetection() {
        if (!this.zxing) {
            this.showError('QR code library not loaded');
            return;
        }

        this.isScanning = true;
        const codeReader = new this.zxing.BrowserQRCodeReader();

        // Start scanning every 300ms
        this.scanInterval = setInterval(async () => {
            if (!this.isScanning) {
                clearInterval(this.scanInterval);
                return;
            }

            try {
                // Check if video is ready
                if (this.video.readyState !== this.video.HAVE_ENOUGH_DATA) {
                    return;
                }

                // Set canvas size to match video
                this.canvas.width = this.video.videoWidth;
                this.canvas.height = this.video.videoHeight;

                // Draw video frame to canvas
                this.context.drawImage(this.video, 0, 0, this.canvas.width, this.canvas.height);

                // Try to decode QR code
                const result = await codeReader.decodeFromCanvas(this.canvas);

                if (result && result.text) {
                    console.log('QR Code detected:', result.text);
                    this.stopScanning();
                    this.processQRCode(result.text);
                }
            } catch (error) {
                // No QR code found, continue scanning
                // This is expected behavior
            }
        }, 300);
    }

    showScannerOverlay() {
        const overlay = document.getElementById('scanner-overlay');
        if (overlay) {
            overlay.style.display = 'flex';
        }
    }

    hideScannerOverlay() {
        const overlay = document.getElementById('scanner-overlay');
        if (overlay) {
            overlay.style.display = 'none';
        }
    }

    stopScanning() {
        if (!this.isScanning) {
            return;
        }

        this.isScanning = false;

        // Stop scanning interval
        if (this.scanInterval) {
            clearInterval(this.scanInterval);
            this.scanInterval = null;
        }

        // Stop video stream
        if (this.stream) {
            this.stream.getTracks().forEach(track => track.stop());
            this.stream = null;
        }

        // Hide video and overlay
        if (this.video) {
            this.video.style.display = 'none';
            this.video.srcObject = null;
        }

        this.hideScannerOverlay();
        this.updateUI(false);
        console.log('Scanner stopped');
    }

    async processQRCode(qrData) {
        try {
            this.showStatus('Processing QR code...', 'info');

            const response = await fetch('/QRCode/ProcessQRCode', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    'RequestVerificationToken': document.querySelector('input[name="__RequestVerificationToken"]').value
                },
                body: JSON.stringify({ qrCode: qrData })
            });

            const result = await response.json();

            if (result.success) {
                this.showStatus(result.message, 'success');
                // Reload page to show results
                setTimeout(() => {
                    window.location.reload();
                }, 2000);
            } else {
                this.showStatus(result.message, 'error');
            }

        } catch (error) {
            console.error('Error processing QR code:', error);
            this.showStatus('Error processing QR code: ' + error.message, 'error');
        }
    }

    updateUI(isScanning) {
        const startBtn = document.getElementById('start-camera');
        const stopBtn = document.getElementById('stop-camera');
        const status = document.getElementById('scanner-status');

        if (startBtn) {
            startBtn.style.display = isScanning ? 'none' : 'inline-block';
        }

        if (stopBtn) {
            stopBtn.style.display = isScanning ? 'inline-block' : 'none';
        }

        if (status) {
            if (isScanning) {
                status.innerHTML = `
                    <div class="alert alert-success">
                        <i class="fas fa-camera me-2"></i>
                        Camera active - Point QR code at the camera
                    </div>
                `;
            } else {
                status.innerHTML = `
                    <div class="alert alert-info">
                        <i class="fas fa-info-circle me-2"></i>
                        Click "Start Auto-Scanning" to begin automatic QR code detection
                    </div>
                `;
            }
        }
    }

    showStatus(message, type) {
        const status = document.getElementById('scanner-status');
        if (!status) return;

        const alertClass = type === 'success' ? 'alert-success' : 
                          type === 'error' ? 'alert-danger' : 'alert-info';
        
        const iconClass = type === 'success' ? 'fa-check-circle' : 
                         type === 'error' ? 'fa-exclamation-circle' : 'fa-info-circle';

        status.innerHTML = `
            <div class="alert ${alertClass}">
                <i class="fas ${iconClass} me-2"></i>
                ${message}
            </div>
        `;
    }

    showError(message) {
        this.showStatus(message, 'error');
    }
}

// Toggle manual input
function toggleManualInput() {
    const scannerCard = document.querySelector('.card.shadow-sm.mb-4');
    const manualCard = document.getElementById('manual-input-card');
    
    if (scannerCard && manualCard) {
        if (manualCard.style.display === 'none') {
            scannerCard.style.display = 'none';
            manualCard.style.display = 'block';
        } else {
            scannerCard.style.display = 'block';
            manualCard.style.display = 'none';
        }
    }
}

// Initialize scanner when DOM is loaded
document.addEventListener('DOMContentLoaded', function() {
    window.qrScanner = new QRScanner();
});