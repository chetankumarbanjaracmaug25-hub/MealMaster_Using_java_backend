import { useEffect, useState } from 'react';
import { Button, Container, Spinner, Table, Modal } from 'react-bootstrap';
import { toast } from 'react-toastify';
import { apiRequest } from '../api/http';
import { useAuth } from '../auth/useAuth';
import { useNavigate } from 'react-router-dom';
import OrderMapView from './OrderMapView';

export default function UserDashboard() {
  const { user } = useAuth();
  const navigate = useNavigate();
  const [loading, setLoading] = useState(false);
  const [orders, setOrders] = useState([]);
  const [selectedOrder, setSelectedOrder] = useState(null);

  useEffect(() => {
    let cancelled = false;
    async function load() {
      setLoading(true);
      try {
        const data = await apiRequest('/orders/me', { token: user.token });
        if (!cancelled) setOrders(Array.isArray(data) ? data : []);
      } catch (e) {
        if (!cancelled) toast.error(e.message);
      } finally {
        if (!cancelled) setLoading(false);
      }
    }
    load();
    return () => {
      cancelled = true;
    };
  }, [user.token]);

  return (
    <Container className="mt-4 mb-5">
      <div className="d-flex justify-content-between align-items-center">
        <h3>My Subscriptions</h3>
        <Button variant="success" onClick={() => navigate('/subscriptions')}>
          Browse Plans
        </Button>
      </div>

      <hr />

      {loading ? (
        <div className="d-flex justify-content-center py-5">
          <Spinner />
        </div>
      ) : (
        <Table bordered hover responsive>
          <thead style={{ backgroundColor: '#f5f5f5' }}>
            <tr>
              <th>Order ID</th>
              <th>Subscription ID</th>
              <th>Vendor ID</th>
              <th>Days</th>
              <th>Amount</th>
              <th>Start Date</th>
              <th>End Date</th>
              <th>Status</th>
              <th>Actions</th>
            </tr>
          </thead>
          <tbody>
            {orders.map((o) => (
              <tr key={o.id}>
                <td>{o.id}</td>
                <td>{o.subscriptionId}</td>
                <td>{o.vendorId}</td>
                <td>{o.durationDays}</td>
                <td>₹{o.amount}</td>
                <td>{new Date(o.startDate).toLocaleDateString()}</td>
                <td>{new Date(o.endDate).toLocaleDateString()}</td>
                <td>{o.status}</td>
                <td>
                  <Button
                    size="sm"
                    variant="primary"
                    onClick={() => setSelectedOrder(o)}
                  >
                    View Details
                  </Button>
                </td>
              </tr>
            ))}
            {orders.length === 0 ? (
              <tr>
                <td colSpan={9} className="text-center text-muted">
                  No subscriptions purchased yet.
                </td>
              </tr>
            ) : null}
          </tbody>
        </Table>
      )}

      {/* Order Details Modal with Map */}
      <Modal show={!!selectedOrder} onHide={() => setSelectedOrder(null)} size="lg" centered>
        <Modal.Header closeButton>
          <Modal.Title>Order Details - #{selectedOrder?.id}</Modal.Title>
        </Modal.Header>
        <Modal.Body>
          {selectedOrder && (
            <>
              <div className="mb-3">
                <h6>Order Information</h6>
                <div className="row">
                  <div className="col-md-6">
                    <small className="text-muted">Subscription ID:</small>
                    <div className="mb-2">{selectedOrder.subscriptionId}</div>
                    <small className="text-muted">Vendor ID:</small>
                    <div className="mb-2">{selectedOrder.vendorId}</div>
                    <small className="text-muted">Duration:</small>
                    <div className="mb-2">{selectedOrder.durationDays} days</div>
                  </div>
                  <div className="col-md-6">
                    <small className="text-muted">Amount:</small>
                    <div className="mb-2">₹{selectedOrder.amount}</div>
                    <small className="text-muted">Status:</small>
                    <div className="mb-2">
                      <span className="badge bg-success">{selectedOrder.status}</span>
                    </div>
                    <small className="text-muted">Order Date:</small>
                    <div className="mb-2">{selectedOrder.orderDate ? new Date(selectedOrder.orderDate).toLocaleString() : '-'}</div>
                  </div>
                </div>
              </div>

              <hr />

              <div className="mb-3">
                <h6>Delivery Period</h6>
                <div className="row">
                  <div className="col-md-6">
                    <small className="text-muted">Start Date:</small>
                    <div>{new Date(selectedOrder.startDate).toLocaleDateString()}</div>
                  </div>
                  <div className="col-md-6">
                    <small className="text-muted">End Date:</small>
                    <div>{new Date(selectedOrder.endDate).toLocaleDateString()}</div>
                  </div>
                </div>
              </div>

              <hr />

              <OrderMapView order={selectedOrder} />
            </>
          )}
        </Modal.Body>
        <Modal.Footer>
          {selectedOrder && selectedOrder.status === 'CONFIRMED' && (
            <Button
              variant="outline-success"
              onClick={async () => {
                try {
                  const blob = await apiRequest(`/orders/${selectedOrder.id}/receipt`, {
                    token: user.token,
                    responseType: 'blob'
                  });
                  const pdfBlob = new Blob([blob], { type: 'application/pdf' });
                  const url = window.URL.createObjectURL(pdfBlob);
                  const a = document.createElement('a');
                  a.href = url;
                  a.download = `receipt_${selectedOrder.id}.pdf`;
                  document.body.appendChild(a);
                  a.click();
                  window.URL.revokeObjectURL(url);
                  document.body.removeChild(a);
                  toast.success('Receipt downloaded successfully');
                } catch (e) {
                  toast.error('Failed to download receipt: ' + e.message);
                }
              }}
            >
              📄 Download Receipt
            </Button>
          )}
          <Button variant="secondary" onClick={() => setSelectedOrder(null)}>
            Close
          </Button>
        </Modal.Footer>
      </Modal>
    </Container>
  );
}
