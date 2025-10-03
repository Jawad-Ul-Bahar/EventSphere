/* QR Scan Debug Helper - verbose diagnostics for camera/QR issues */
(function(){
  const state = {
    logs: [],
    logEl: null,
  };

  function ts(){
    const d = new Date();
    return d.toISOString().split('T')[1].replace('Z','');
  }

  function write(line){
    const text = `[${ts()}] ${line}`;
    state.logs.push(text);
    console.log(text);
    if (state.logEl) {
      const div = document.createElement('div');
      div.textContent = text;
      state.logEl.appendChild(div);
      if (state.logEl.childNodes.length > 500) state.logEl.removeChild(state.logEl.firstChild);
    }
  }

  async function testBarcodeDetector(){
    write('Testing native BarcodeDetector API...');
    if (!('BarcodeDetector' in window)) {
      write('BarcodeDetector not supported in this browser.');
      return false;
    }
    try {
      const formats = await BarcodeDetector.getSupportedFormats();
      write(`BarcodeDetector supported formats: ${formats.join(', ')}`);
      const supportsQR = formats && formats.includes('qr_code');
      write(`QR code support: ${supportsQR}`);
      if (supportsQR) {
        const detector = new BarcodeDetector({ formats: ['qr_code'] });
        write('BarcodeDetector instance created successfully.');
        return true;
      }
      return false;
    } catch (err) {
      write('BarcodeDetector error: ' + (err && err.message ? err.message : err));
      return false;
    }
  }

  async function enumerateDevices(){
    try{
      if (!navigator.mediaDevices || !navigator.mediaDevices.enumerateDevices){
        write('navigator.mediaDevices.enumerateDevices not supported.');
        return [];
      }
      const devices = await navigator.mediaDevices.enumerateDevices();
      const cams = devices.filter(d => d.kind === 'videoinput');
      write(`Media devices: total=${devices.length}, cameras=${cams.length}`);
      cams.forEach((c,i)=> write(`  camera[${i}] id=${(c.deviceId||'').slice(0,8)} label="${c.label||'(no label)'}"`));
      return cams;
    }catch(err){
      write('enumerateDevices error: ' + (err && err.message ? err.message : err));
      return [];
    }
  }

  async function testGetUserMedia(){
    try{
      if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia){
        write('getUserMedia not supported.');
        return false;
      }
      write('Requesting camera permission with minimal constraints ...');
      const stream = await navigator.mediaDevices.getUserMedia({ video: true, audio: false });
      write('Camera permission granted. Stopping test stream.');
      stream.getTracks().forEach(t=>t.stop());
      return true;
    }catch(err){
      write('getUserMedia error: ' + (err && err.name ? `${err.name}: ` : '') + (err && err.message ? err.message : err));
      return false;
    }
  }

  async function testNativeScanner(){
    write('Testing native scanner with BarcodeDetector...');
    const cams = await enumerateDevices();
    if (cams.length === 0) { write('No cameras available for testing.'); return false; }
    
    const preferred = cams.find(c=>/back|rear|environment/i.test(c.label||'')) || cams[cams.length-1];
    write(`Testing with camera: ${preferred.label || '(no label)'}`);
    
    try {
      const stream = await navigator.mediaDevices.getUserMedia({
        video: { deviceId: preferred.deviceId, width: { ideal: 1280 }, height: { ideal: 720 } },
        audio: false
      });
      write('Camera stream obtained successfully.');
      
      const detector = new BarcodeDetector({ formats: ['qr_code'] });
      const video = document.createElement('video');
      video.srcObject = stream;
      video.play();
      
      await new Promise(resolve => setTimeout(resolve, 1000));
      
      const codes = await detector.detect(video);
      write(`Detection test completed. Found ${codes.length} codes.`);
      
      stream.getTracks().forEach(t => t.stop());
      return true;
    } catch (err) {
      write('Native scanner test error: ' + (err && err.message ? err.message : err));
      return false;
    }
  }

  async function testApiCall(){
    try{
      write('Testing POST /QRCode/ProcessQRCode with dummy payload ...');
      const res = await fetch('/QRCode/ProcessQRCode', {
        method:'POST',
        headers:{ 'Content-Type':'application/json' },
        body: JSON.stringify({ qrData: 'DEBUG-PING' })
      });
      write(`API status: ${res.status}`);
      const json = await res.json().catch(()=>({}));
      write('API body: ' + JSON.stringify(json));
    }catch(err){
      write('API call error: ' + (err && err.message ? err.message : err));
    }
  }

  async function testJsQRLibrary(){
    write('Testing jsQR library availability...');
    try {
      const script = document.createElement('script');
      script.src = 'https://cdn.jsdelivr.net/npm/jsqr@1.4.0/dist/jsQR.min.js';
      await new Promise((resolve, reject) => {
        script.onload = resolve;
        script.onerror = reject;
        document.head.appendChild(script);
      });
      
      if (window.jsQR) {
        write('jsQR library loaded successfully from CDN');
        return true;
      } else {
        write('jsQR library failed to load from CDN');
        return false;
      }
    } catch (err) {
      write('jsQR library test error: ' + (err && err.message ? err.message : err));
      return false;
    }
  }

  async function testCanvasQRDetection(){
    write('Testing canvas-based QR detection...');
    try {
      if (!window.jsQR) {
        write('jsQR library not available for canvas test');
        return false;
      }
      
      const canvas = document.createElement('canvas');
      canvas.width = 200;
      canvas.height = 200;
      const context = canvas.getContext('2d');
      
      context.fillStyle = '#ffffff';
      context.fillRect(0, 0, 200, 200);
      context.fillStyle = '#000000';
      context.fillRect(50, 50, 100, 100);
      
      const imageData = context.getImageData(0, 0, 200, 200);
      const result = window.jsQR(imageData.data, imageData.width, imageData.height);
      
      write(`Canvas QR detection test completed. Result: ${result ? 'Success' : 'No QR found (expected)'}`);
      return true;
    } catch (err) {
      write('Canvas QR detection test error: ' + (err && err.message ? err.message : err));
      return false;
    }
  }

  async function runDiagnostics(){
    state.logEl && (state.logEl.innerHTML = '');
    write('===== QR SCAN DIAGNOSTICS START =====');
    write(`Location: ${location.href}`);
    write(`SecureContext: ${window.isSecureContext}`);
    write(`UserAgent: ${navigator.userAgent}`);
    write(`MediaDevices: ${!!navigator.mediaDevices}`);
    write(`HTTPS Required: ${!window.isSecureContext ? 'YES - Camera access requires HTTPS or localhost' : 'NO - Secure context available'}`);
    
    const barcodeDetectorSupported = await testBarcodeDetector();
    const jsQRAvailable = await testJsQRLibrary();
    const canvasQRWorking = await testCanvasQRDetection();
    
    await enumerateDevices();
    await testGetUserMedia();
    await testNativeScanner();
    await testApiCall();
    
    write('===== COMPATIBILITY SUMMARY =====');
    write(`Native BarcodeDetector: ${barcodeDetectorSupported ? 'SUPPORTED' : 'NOT SUPPORTED'}`);
    write(`jsQR Library: ${jsQRAvailable ? 'AVAILABLE' : 'NOT AVAILABLE'}`);
    write(`Canvas QR Detection: ${canvasQRWorking ? 'WORKING' : 'NOT WORKING'}`);
    write(`Camera Access: ${navigator.mediaDevices ? 'SUPPORTED' : 'NOT SUPPORTED'}`);
    
    if (barcodeDetectorSupported) {
      write('RECOMMENDATION: Use native BarcodeDetector (fastest, most reliable)');
    } else if (jsQRAvailable && canvasQRWorking) {
      write('RECOMMENDATION: Use jsQR library with canvas detection');
    } else {
      write('RECOMMENDATION: Use manual input fallback');
    }
    
    write('===== QR SCAN DIAGNOSTICS END =====');
  }

  function attach(options){
    const { logContainerId='debugLog', runBtnId='runDiagnosticsBtn', copyBtnId='copyDiagnosticsBtn' } = options||{};
    state.logEl = document.getElementById(logContainerId);
    const runBtn = document.getElementById(runBtnId);
    const copyBtn = document.getElementById(copyBtnId);
    if (runBtn){ runBtn.addEventListener('click', runDiagnostics); }
    if (copyBtn){
      copyBtn.addEventListener('click', async ()=>{
        const blob = new Blob([state.logs.join('\n')], { type:'text/plain' });
        const text = await blob.text();
        try { await navigator.clipboard.writeText(text); write('Logs copied to clipboard.'); }
        catch { write('Failed to copy logs to clipboard.'); }
      });
    }
    write('Debug helper attached. Click "Run Diagnostics" to start.');
  }

  window.qrDebug = { attach, runDiagnostics };
})();


