import express from 'express';
import dotenv from 'dotenv';
import { MexcFuturesClient, MexcFuturesWebSocket } from 'mexc-futures-sdk';
import axios from 'axios';
import { HttpProxyAgent } from 'http-proxy-agent';
import { HttpsProxyAgent } from 'https-proxy-agent';

// Load environment variables
dotenv.config({ path: '../.env' });

const app = express();
const PORT = process.env.NODE_SERVER_PORT || 3000;
const DEBUG = process.env.DEBUG === 'true';

// Global SDK instances
let mexcClient = null;
let mexcWebSocket = null;
let proxyAgent = null;

// Middleware
app.use(express.json());

// Helper function to log
const log = (level, message, data = null) => {
    const timestamp = new Date().toLocaleTimeString();
    console.log(`[${timestamp}] ${level}: ${message}`, data || '');
};

// Parse proxy URL and create agents
const setupProxyAgents = () => {
    try {
        const proxyUrl = process.env.PROXY_URL;
        if (!proxyUrl) {
            throw new Error('PROXY_URL not set in .env');
        }

        const httpAgent = new HttpProxyAgent(proxyUrl);
        const httpsAgent = new HttpsProxyAgent(proxyUrl);

        proxyAgent = { httpAgent, httpsAgent };
        log('✅', 'Proxy agents configured', proxyUrl);
    } catch (error) {
        log('❌', 'Failed to setup proxy agents:', error.message);
        throw error;
    }
};

// Initialize MEXC client with proxy
const initializeMexcClient = () => {
    try {
        const authToken = process.env.AUTH_TOKEN;
        if (!authToken) {
            throw new Error('AUTH_TOKEN not set in .env');
        }

        mexcClient = new MexcFuturesClient({
            authToken: authToken,
            baseURL: 'https://futures.mexc.com/api/v1',
            timeout: 30000,
            logLevel: DEBUG ? 'DEBUG' : 'INFO'
        });

        log('✅', 'MEXC Client initialized');
    } catch (error) {
        log('❌', 'Failed to initialize MEXC Client:', error.message);
        throw error;
    }
};

// Initialize WebSocket
const initializeMexcWebSocket = () => {
    try {
        const apiKey = process.env.API_KEY;
        const apiSecret = process.env.API_SECRET;

        if (!apiKey || !apiSecret) {
            throw new Error('API_KEY or API_SECRET not set in .env');
        }

        mexcWebSocket = new MexcFuturesWebSocket({
            apiKey: apiKey,
            secretKey: apiSecret,
            autoReconnect: true,
            reconnectInterval: 5000,
            pingInterval: 15000,
            logLevel: DEBUG ? 'DEBUG' : 'INFO'
        });

        // Event handlers
        mexcWebSocket.on('connected', () => {
            log('✅', 'WebSocket connected');
        });

        mexcWebSocket.on('login', () => {
            log('✅', 'WebSocket login successful');
        });

        mexcWebSocket.on('error', (error) => {
            log('❌', 'WebSocket error:', error.message);
        });

        mexcWebSocket.on('disconnected', (data) => {
            log('⚠️', 'WebSocket disconnected:', `code: ${data.code}, reason: ${data.reason}`);
        });

        // Auto-reconnect WebSocket
        mexcWebSocket.connect().catch(err => {
            log('⚠️', 'Initial WebSocket connection failed:', err.message);
        });

        log('✅', 'MEXC WebSocket initialized');
    } catch (error) {
        log('❌', 'Failed to initialize MEXC WebSocket:', error.message);
        throw error;
    }
};

// Routes

// Health check
app.get('/health', (req, res) => {
    res.json({
        status: 'ok',
        mexcClientReady: mexcClient !== null,
        webSocketConnected: mexcWebSocket?.connected || false,
        webSocketLoggedIn: mexcWebSocket?.loggedIn || false
    });
});

// Submit order
app.post('/order/submit', async (req, res) => {
    try {
        if (!mexcClient) {
            return res.status(503).json({ success: false, error: 'MEXC Client not ready' });
        }

        const orderParams = req.body;

        // Normalize field names: convert PascalCase (from C#) to camelCase (for SDK)
        const normalizedParams = {
            symbol: orderParams.Symbol,
            price: orderParams.Price,
            vol: orderParams.Vol,
            side: orderParams.Side,
            type: orderParams.Type,  // This is the critical line - Type from C# → type for SDK
            openType: orderParams.OpenType,
            leverage: orderParams.Leverage
        };

        log('📤', 'Submitting order:', JSON.stringify(normalizedParams));

        const result = await mexcClient.submitOrder(normalizedParams);

        log('✅', 'Order submitted:', result);
        res.json(result);
    } catch (error) {
        log('❌', 'Order submission failed:', error.message);
        res.status(400).json({
            success: false,
            error: error.message,
            details: error.response?.data || null
        });
    }
});

// Cancel order
app.post('/order/cancel', async (req, res) => {
    try {
        if (!mexcClient) {
            return res.status(503).json({ success: false, error: 'MEXC Client not ready' });
        }

        const { orderIds } = req.body;
        log('📤', 'Canceling orders:', orderIds);

        const result = await mexcClient.cancelOrder(orderIds);

        log('✅', 'Orders canceled:', result);
        res.json(result);
    } catch (error) {
        log('❌', 'Order cancellation failed:', error.message);
        res.status(400).json({
            success: false,
            error: error.message,
            details: error.response?.data || null
        });
    }
});

// Get ticker
app.get('/market/ticker/:symbol', async (req, res) => {
    try {
        if (!mexcClient) {
            return res.status(503).json({ success: false, error: 'MEXC Client not ready' });
        }

        const { symbol } = req.params;
        const result = await mexcClient.getTicker(symbol);

        res.json(result);
    } catch (error) {
        log('❌', 'Get ticker failed:', error.message);
        res.status(400).json({
            success: false,
            error: error.message
        });
    }
});

// Get contract details
app.get('/market/contract-detail', async (req, res) => {
    try {
        if (!mexcClient) {
            return res.status(503).json({ success: false, error: 'MEXC Client not ready' });
        }

        const { symbol } = req.query;
        const result = await mexcClient.getContractDetail(symbol);

        res.json(result);
    } catch (error) {
        log('❌', 'Get contract detail failed:', error.message);
        res.status(400).json({
            success: false,
            error: error.message
        });
    }
});

// Get open positions
app.get('/account/positions', async (req, res) => {
    try {
        if (!mexcClient) {
            return res.status(503).json({ success: false, error: 'MEXC Client not ready' });
        }

        const { symbol } = req.query;
        const result = await mexcClient.getOpenPositions(symbol);

        res.json(result);
    } catch (error) {
        log('❌', 'Get positions failed:', error.message);
        res.status(400).json({
            success: false,
            error: error.message
        });
    }
});

// Get account asset
app.get('/account/asset/:currency', async (req, res) => {
    try {
        if (!mexcClient) {
            return res.status(503).json({ success: false, error: 'MEXC Client not ready' });
        }

        const { currency } = req.params;
        const result = await mexcClient.getAccountAsset(currency);

        res.json(result);
    } catch (error) {
        log('❌', 'Get account asset failed:', error.message);
        res.status(400).json({
            success: false,
            error: error.message
        });
    }
});

// Get risk limit
app.get('/account/risk-limit', async (req, res) => {
    try {
        if (!mexcClient) {
            return res.status(503).json({ success: false, error: 'MEXC Client not ready' });
        }

        const result = await mexcClient.getRiskLimit();

        res.json(result);
    } catch (error) {
        log('❌', 'Get risk limit failed:', error.message);
        res.status(400).json({
            success: false,
            error: error.message
        });
    }
});

// Get contract depth
app.get('/market/depth/:symbol', async (req, res) => {
    try {
        if (!mexcClient) {
            return res.status(503).json({ success: false, error: 'MEXC Client not ready' });
        }

        const { symbol } = req.params;
        const { limit } = req.query;
        const result = await mexcClient.getContractDepth(symbol, limit ? parseInt(limit) : undefined);

        res.json(result);
    } catch (error) {
        log('❌', 'Get depth failed:', error.message);
        res.status(400).json({
            success: false,
            error: error.message
        });
    }
});

// Get order by ID
app.get('/order/:orderId', async (req, res) => {
    try {
        if (!mexcClient) {
            return res.status(503).json({ success: false, error: 'MEXC Client not ready' });
        }

        const { orderId } = req.params;
        const result = await mexcClient.getOrder(orderId);

        res.json(result);
    } catch (error) {
        log('❌', 'Get order failed:', error.message);
        res.status(400).json({
            success: false,
            error: error.message
        });
    }
});

// Subscribe to WebSocket updates
app.post('/websocket/subscribe', (req, res) => {
    try {
        if (!mexcWebSocket || !mexcWebSocket.connected) {
            return res.status(503).json({ success: false, error: 'WebSocket not connected' });
        }

        if (!mexcWebSocket.loggedIn) {
            mexcWebSocket.login().then(() => {
                mexcWebSocket.subscribeToAll();
                log('✅', 'WebSocket subscribed to all events');
            });
        } else {
            mexcWebSocket.subscribeToAll();
        }

        res.json({ success: true, message: 'Subscribed to all events' });
    } catch (error) {
        log('❌', 'WebSocket subscription failed:', error.message);
        res.status(400).json({ success: false, error: error.message });
    }
});

// Get WebSocket status
app.get('/websocket/status', (req, res) => {
    res.json({
        connected: mexcWebSocket?.connected || false,
        loggedIn: mexcWebSocket?.loggedIn || false
    });
});

// Error handling middleware
app.use((err, req, res, next) => {
    log('❌', 'Unhandled error:', err.message);
    res.status(500).json({ success: false, error: 'Internal server error' });
});

// Start server
const startServer = async () => {
    try {
        // Setup proxy first
        setupProxyAgents();

        // Initialize clients
        initializeMexcClient();
        initializeMexcWebSocket();

        // Start Express server
        app.listen(PORT, () => {
            log('✅', `🚀 MEXC SDK Server running on port ${PORT}`);
            log('✅', `Health check: http://localhost:${PORT}/health`);
        });
    } catch (error) {
        log('❌', '🚨 Failed to start server:', error.message);
        process.exit(1);
    }
};

// Graceful shutdown
process.on('SIGINT', () => {
    log('⚠️', 'Shutting down server...');
    if (mexcWebSocket) {
        mexcWebSocket.disconnect();
    }
    process.exit(0);
});

startServer();
