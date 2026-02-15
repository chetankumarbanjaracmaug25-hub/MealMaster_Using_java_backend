import { useEffect, useState } from 'react';
import { Container, Spinner, Table, Modal, Button } from 'react-bootstrap';
import { toast } from 'react-toastify';
import { apiRequest } from '../api/http';
import { useAuth } from '../auth/useAuth';
import OrderMapView from './OrderMapView';

export default function VendorOrders() {
  const { user } = useAuth();
  const [loading, setLoading] = useState(false);
  const [orders, setOrders] = useState([]);
  const [selectedOrder, setSelectedOrder] = useState(null);

  useEffect(() => {
    let cancelled = false;
    async function load() {
      setLoading(true);
      try {
        const data = await apiRequest('/orders/vendor', { token: user.token });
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
      <h3>Subscription Orders</h3>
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
              <th>User ID</th>
              <th>Subscription ID</th>
              <th>Days</th>
              <th>Amount</th>
              <th>Start Date</th>
              <th>End Date</th>
              <th>Address</th>
              <th>Status</th>
              <th>Created</th>
              <th>Actions</th>
            </tr>
          </thead>
          <tbody>
            {orders.map((o) => (
              <tr key={o.id}>
                <td>{o.id}</td>
                <td>{o.userId}</td>
                <td>{o.subscriptionId}</td>
                <td>{o.durationDays}</td>
                <td>₹{o.amount}</td>
                <td>{o.startDate ? new Date(o.startDate).toLocaleDateString() : '-'}</td>
                <td>{o.endDate ? new Date(o.endDate).toLocaleDateString() : '-'}</td>
                <td>
                  {o.address ? (
                    <div className="small">
                      <div>{o.address.addressLine}</div>
                      <div>{o.address.city}, {o.address.state} - {o.address.pincode}</div>
                      {o.latitude && (
                        <div className="text-primary mt-1">
                          📍 {o.latitude.toFixed(4)}, {o.longitude.toFixed(4)}
                        </div>
                      )}
                    </div>
                  ) : (
                    <span className="text-muted">No address</span>
                  )}
                </td>
                <td>{o.status}</td>
                <td>{o.createdAtUtc ? new Date(o.createdAtUtc).toLocaleString() : '-'}</td>
                <td>
                  <Button
                    size="sm"
                    variant="primary"
                    onClick={() => setSelectedOrder(o)}
                  >
                    View Map
                  </Button>
                </td>
              </tr>
            ))}
            {orders.length === 0 ? (
              <tr>
                <td colSpan={11} className="text-center text-muted">
                  No orders yet.
                </td>
              </tr>
            ) : null}
          </tbody>
        </Table>
      )}

      {/* Order Details Modal with Map for Vendor */}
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
                    <small className="text-muted">User ID:</small>
                    <div className="mb-2">{selectedOrder.userId}</div>
                    <small className="text-muted">Subscription ID:</small>
                    <div className="mb-2">{selectedOrder.subscriptionId}</div>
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
                    <small className="text-muted">Created At:</small>
                    <div className="mb-2">{selectedOrder.createdAtUtc ? new Date(selectedOrder.createdAtUtc).toLocaleString() : '-'}</div>
                  </div>
                </div>
              </div>

              <hr />

              <div className="mb-3">
                <h6>Delivery Period</h6>
                <div className="row">
                  <div className="col-md-6">
                    <small className="text-muted">Start Date:</small>
                    <div>{selectedOrder.startDate ? new Date(selectedOrder.startDate).toLocaleDateString() : '-'}</div>
                  </div>
                  <div className="col-md-6">
                    <small className="text-muted">End Date:</small>
                    <div>{selectedOrder.endDate ? new Date(selectedOrder.endDate).toLocaleDateString() : '-'}</div>
                  </div>
                </div>
              </div>

              <hr />

              <OrderMapView order={selectedOrder} />
            </>
          )}
        </Modal.Body>
        <Modal.Footer>
          <Button variant="secondary" onClick={() => setSelectedOrder(null)}>
            Close
          </Button>
        </Modal.Footer>
      </Modal>
    </Container>
  );
}
