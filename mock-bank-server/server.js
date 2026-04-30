const express = require('express');
const app = express();
app.use(express.json());

const PORT = process.env.PORT || 8001;
const WEBHOOK_CALLBACK_URL = process.env.WEBHOOK_CALLBACK_URL || 'http://localhost:8000/api/webhooks/bank-callback';
const DELAY_MIN = parseInt(process.env.PROCESSING_DELAY_MIN || '2') * 1000;
const DELAY_MAX = parseInt(process.env.PROCESSING_DELAY_MAX || '5') * 1000;
const ERROR_RATE = parseFloat(process.env.ERROR_RATE || '0.1');

const proposals = {};

function randomDelay() {
  return Math.floor(Math.random() * (DELAY_MAX - DELAY_MIN + 1)) + DELAY_MIN;
}

function randomProtocol() {
  return 'MOCK-' + Math.random().toString(36).substring(2, 10).toUpperCase();
}

async function sendWebhook(payload) {
  try {
    const res = await fetch(WEBHOOK_CALLBACK_URL, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(payload)
    });
    console.log(`[Webhook] POST ${WEBHOOK_CALLBACK_URL} -> ${res.status}`);
  } catch (err) {
    console.error(`[Webhook] Failed: ${err.message}`);
  }
}

app.get('/health', (req, res) => {
  res.json({ status: 'ok', service: 'mock-bank-server' });
});

app.post('/api/simular', (req, res) => {
  const { cpf, amount, installments } = req.body;
  console.log(`[Simular] cpf=${cpf} amount=${amount} installments=${installments}`);
  if (!cpf || !amount || !installments)
    return res.status(400).json({ error: 'Missing required fields' });

  const protocol = randomProtocol();
  proposals[protocol] = { cpf, amount, installments, status: 'processing', type: 'simulation' };

  setTimeout(async () => {
    if (Math.random() < ERROR_RATE) {
      proposals[protocol].status = 'simulation_failed';
      console.log(`[Simular] ${protocol} -> simulation_failed`);
      await sendWebhook({ protocol, event: 'simulation_failed', status: 'rejected', data: null });
    } else {
      const interestRate = parseFloat((Math.random() * 3 + 0.5).toFixed(2));
      const installmentValue = parseFloat(((amount * (1 + interestRate / 100)) / installments).toFixed(2));
      const totalAmount = parseFloat((installmentValue * installments).toFixed(2));
      proposals[protocol] = { ...proposals[protocol], status: 'simulated', interestRate, installmentValue };
      console.log(`[Simular] ${protocol} -> simulation_completed rate=${interestRate}%`);
      await sendWebhook({
        protocol, event: 'simulation_completed', status: 'approved',
        data: { interestRate, installmentValue, totalAmount, approvedAmount: amount }
      });
    }
  }, randomDelay());

  res.status(202).json({ protocol });
});

app.post('/api/incluir', (req, res) => {
  const { protocol, client_data } = req.body;
  console.log(`[Incluir] protocol=${protocol} client=${client_data && client_data.name}`);
  if (!protocol) return res.status(400).json({ error: 'Missing required field: protocol' });

  const existing = proposals[protocol];
  if (!existing) return res.status(404).json({ error: `Protocol ${protocol} not found` });

  proposals[protocol].status = 'submitted';

  setTimeout(async () => {
    if (Math.random() < ERROR_RATE) {
      proposals[protocol].status = 'rejected';
      console.log(`[Incluir] ${protocol} -> proposal_rejected`);
      await sendWebhook({ protocol, event: 'proposal_rejected', status: 'rejected', data: null });
    } else {
      proposals[protocol].status = 'approved';
      console.log(`[Incluir] ${protocol} -> proposal_approved`);
      await sendWebhook({
        protocol, event: 'proposal_approved', status: 'approved',
        data: { interestRate: existing.interestRate || null, installmentValue: existing.installmentValue || null, totalAmount: null, approvedAmount: existing.amount }
      });
    }
  }, randomDelay());

  res.status(202).json({ protocol });
});

app.get('/api/consultar/:protocol', (req, res) => {
  const p = proposals[req.params.protocol];
  if (!p) return res.status(404).json({ error: 'Protocol not found' });
  res.json({ protocol: req.params.protocol, ...p });
});

app.post('/api/cancelar/:protocol', (req, res) => {
  if (!proposals[req.params.protocol]) return res.status(404).json({ error: 'Protocol not found' });
  proposals[req.params.protocol].status = 'cancelled';
  res.json({ protocol: req.params.protocol, status: 'cancelled' });
});

app.listen(PORT, () => {
  console.log(`Mock Bank Server on port ${PORT}`);
  console.log(`Webhook URL: ${WEBHOOK_CALLBACK_URL}`);
  console.log(`Error rate: ${ERROR_RATE * 100}% | Delay: ${DELAY_MIN/1000}s-${DELAY_MAX/1000}s`);
});

