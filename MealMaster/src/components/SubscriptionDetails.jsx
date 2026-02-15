import { useEffect, useMemo, useState } from 'react';
import { Button, Card, Col, Container, Form, Row, Spinner, Table, Modal, Carousel } from 'react-bootstrap';
import { useNavigate, useParams } from 'react-router-dom';
import { toast } from 'react-toastify';
import { FaStar, FaRegStar, FaChevronLeft, FaChevronRight } from 'react-icons/fa';
import { apiRequest } from '../api/http';
import { useAuth } from '../auth/useAuth';

export default function SubscriptionDetails() {
  const { id } = useParams();
  const navigate = useNavigate();
  const { user } = useAuth();

  const [loading, setLoading] = useState(false);
  const [subscription, setSubscription] = useState(null);
  const [durationDays, setDurationDays] = useState(7);
  const [purchasing, setPurchasing] = useState(false);
  const [showSummary, setShowSummary] = useState(false);
  const [locating, setLocating] = useState(false);
  const [startDate, setStartDate] = useState(new Date().toISOString().split('T')[0]);
  const [addressData, setAddressData] = useState({
    addressLine: user?.addressLine || '',
    city: user?.city || '',
    state: user?.state || '',
    pincode: user?.pincode || '',
    latitude: null,
    longitude: null
  });

  const [reviews, setReviews] = useState([]);
  const [reviewLoading, setReviewLoading] = useState(false);
  const [newReview, setNewReview] = useState({ rating: 5, comment: '', foodImageUrl: '' });
  const [selectedFile, setSelectedFile] = useState(null);
  const [uploading, setUploading] = useState(false);

  const handleAddressChange = (e) => {
    setAddressData({ ...addressData, [e.target.name]: e.target.value });
  };

  useEffect(() => {
    let cancelled = false;
    async function load() {
      setLoading(true);
      try {
        const data = await apiRequest(`/subscriptions/${id}`);
        if (!cancelled) setSubscription(data);
      } catch (e) {
        if (!cancelled) toast.error(e.message);
      } finally {
        if (!cancelled) setLoading(false);
      }
    }
    async function fetchReviews() {
      try {
        const data = await apiRequest(`/reviews/subscription/${id}`);
        if (!cancelled) setReviews(data);
      } catch (e) {
        console.error('Failed to fetch reviews', e);
      }
    }
    load();
    fetchReviews();
    return () => {
      cancelled = true;
    };
  }, [id]);

  const price = useMemo(() => {
    if (!subscription) return 0;
    if (durationDays === 7) return subscription.price7;
    if (durationDays === 15) return subscription.price15;
    return subscription.price30;
  }, [subscription, durationDays]);

  function handlePurchase() {
    if (!user) {
      navigate('/login');
      return;
    }
    if (user.role !== 'User') {
      toast.error('Only customers can purchase subscriptions');
      return;
    }

    setShowSummary(true);

    // Get current location
    if (navigator.geolocation) {
      setLocating(true);
      navigator.geolocation.getCurrentPosition(
        (position) => {
          const lat = position.coords.latitude;
          const lng = position.coords.longitude;
          console.log('Detected coords:', lat, lng);
          setAddressData(prev => ({
            ...prev,
            latitude: lat,
            longitude: lng
          }));
          setLocating(false);
          toast.success('Current location detected!');
        },
        (error) => {
          console.error('Error getting location:', error);
          setLocating(false);
          toast.warning('Could not detect exact location. Please ensure location services are enabled.');
        },
        { enableHighAccuracy: true, timeout: 10000, maximumAge: 0 }
      );
    } else {
      toast.warning('Geolocation is not supported by this browser.');
    }
  }

  async function confirmPurchase() {
    setPurchasing(true);
    try {
      const orderPayload = { subscriptionId: subscription.id, durationDays, startDate, ...addressData };
      console.log('Sending order payload:', orderPayload);

      // Create order
      const order = await apiRequest('/orders', {
        method: 'POST',
        token: user.token,
        body: orderPayload
      });

      // Create Razorpay payment (This will return a mock order ID from our backend)
      const paymentData = await apiRequest(`/orders/${order.id}/create-payment`, {
        method: 'POST',
        token: user.token
      });

      // Try loading script with error handling
      let scriptLoaded = true;
      if (!window.Razorpay) {
        try {
          const script = document.createElement('script');
          script.src = 'https://checkout.razorpay.com/v1/checkout.js';
          script.async = true;
          document.body.appendChild(script);
          await new Promise((resolve, reject) => {
            script.onload = resolve;
            script.onerror = () => {
              scriptLoaded = false;
              reject(new Error('Script load failed'));
            };
          });
        } catch (err) {
          scriptLoaded = false;
          console.warn('Razorpay script failed to load, falling back to demo mode');
        }
      }

      const handleVerification = async (paymentId, razorpayOrderId, signature = 'mock_sig') => {
        try {
          // Verify payment (Backend is mocked to always return success)
          await apiRequest(`/orders/${order.id}/verify-payment`, {
            method: 'POST',
            token: user.token,
            body: {
              razorpayPaymentId: paymentId,
              razorpayOrderId: razorpayOrderId,
              razorpaySignature: signature
            }
          });

          // Download receipt as PDF
          const blob = await apiRequest(`/orders/${order.id}/receipt`, {
            method: 'GET',
            token: user.token,
            responseType: 'blob'
          });

          const pdfBlob = new Blob([blob], { type: 'application/pdf' });
          const url = window.URL.createObjectURL(pdfBlob);
          const a = document.createElement('a');
          a.href = url;
          a.download = `receipt_${order.id}.pdf`;
          document.body.appendChild(a);
          a.click();
          window.URL.revokeObjectURL(url);
          document.body.removeChild(a);

          toast.success('Payment successful! Receipt downloaded.');
          setShowSummary(false);
          navigate('/user/dashboard');
        } catch (e) {
          toast.error('Payment verification failed: ' + e.message);
        }
      };

      if (scriptLoaded && window.Razorpay) {
        const options = {
          key: paymentData.keyId,
          amount: paymentData.amount,
          currency: paymentData.currency,
          name: 'MealMaster',
          description: `${subscription.name} - ${durationDays} days`,
          order_id: paymentData.orderId,
          handler: (response) => handleVerification(
            response.razorpay_payment_id,
            response.razorpay_order_id,
            response.razorpay_signature
          ),
          prefill: {
            name: user.name,
            email: user.email,
            contact: user.mobile
          },
          theme: { color: '#28a745' },
          modal: { ondismiss: () => toast.info('Payment cancelled') }
        };

        const rzp = new window.Razorpay(options);
        rzp.open();
      } else {
        // Fallback for Demo Mode
        toast.info('Razorpay script not available. Processing in Demo Mode...');
        setTimeout(() => {
          handleVerification('pay_demo_' + Date.now(), paymentData.orderId);
        }, 1500);
      }
    } catch (e) {
      toast.error(e.message);
    } finally {
      setPurchasing(false);
    }
  }

  const handleReviewSubmit = async (e) => {
    e.preventDefault();
    if (!user) {
      toast.error('Please login to submit a review');
      return;
    }
    if (!newReview.comment.trim()) {
      toast.error('Please add a comment');
      return;
    }

    setReviewLoading(true);
    try {
      let imageUrl = '';

      if (selectedFile) {
        setUploading(true);
        const formData = new FormData();
        formData.append('file', selectedFile);

        // Use relative path if no VITE_API_BASE_URL is set to take advantage of Vite proxy
        const baseUrl = (import.meta.env.VITE_API_BASE_URL || '/api').replace(/\/api$/, '');
        const uploadUrl = `${baseUrl}/api/uploads`;
        console.log('Uploading image to:', uploadUrl);
        console.log('Selected file:', selectedFile);

        const response = await fetch(uploadUrl, {
          method: 'POST',
          headers: {
            'Authorization': `Bearer ${user.token}`
          },
          body: formData
          // No need for JSON content-type, fetch will set multipart/form-data with boundary
        });

        if (!response.ok) {
          const errorText = await response.text();
          console.error('Upload failed response:', response.status, errorText);
          throw new Error(`Image upload failed: ${response.status} ${errorText}`);
        }
        const uploadData = await response.json();
        console.log('Upload successful:', uploadData);
        imageUrl = baseUrl + uploadData.url;
        setUploading(false);
      }

      const reviewData = {
        ...newReview,
        foodImageUrl: imageUrl,
        subscriptionId: Number(id)
      };
      await apiRequest('/reviews', {
        method: 'POST',
        token: user.token,
        body: reviewData
      });
      toast.success('Review submitted successfully');
      setNewReview({ rating: 5, comment: '', foodImageUrl: '' });
      setSelectedFile(null);
      // Reset file input if exists
      const fileInput = document.getElementById('review-image-upload');
      if (fileInput) fileInput.value = '';

      // Refresh reviews
      const data = await apiRequest(`/reviews/subscription/${id}`);
      setReviews(data);
    } catch (e) {
      toast.error('Failed to submit review: ' + e.message);
    } finally {
      setReviewLoading(false);
      setUploading(false);
    }
  };

  const StarRating = ({ rating, interactive = false, onRatingChange }) => {
    return (
      <div className="star-rating">
        {[1, 2, 3, 4, 5].map((star) => (
          <span
            key={star}
            onClick={() => interactive && onRatingChange(star)}
            style={{ cursor: interactive ? 'pointer' : 'default', fontSize: '1.2rem', color: '#ffc107', marginRight: '2px' }}
          >
            {star <= rating ? <FaStar /> : <FaRegStar />}
          </span>
        ))}
      </div>
    );
  };

  const calculateEndDate = (start, duration) => {
    const d = new Date(start);
    d.setDate(d.getDate() + duration);
    return d.toLocaleDateString();
  };

  const formattedEndDate = calculateEndDate(startDate, durationDays);

  if (loading) {
    return (
      <Container className="py-5 d-flex justify-content-center">
        <Spinner />
      </Container>
    );
  }

  if (!subscription) {
    return (
      <Container className="py-5 text-center text-muted">
        Subscription not found.
      </Container>
    );
  }

  return (
    <Container className="mt-4 mb-5" style={{ maxWidth: 900 }}>
      <h3 className="text-center mb-4">Subscription Details</h3>

      <Card className="p-3 shadow-sm">
        <Row>
          <Col md={4} className="text-center">
            {subscription.imageUrl ? (
              <img src={subscription.imageUrl} alt={subscription.name} className="img-fluid rounded" />
            ) : null}
          </Col>
          <Col md={8}>
            <h4>{subscription.name}</h4>
            <div className="text-muted">{subscription.city} • {subscription.planType}</div>
            <div className="mt-2">
              <strong>Vendor ID:</strong> {subscription.vendorId}
            </div>
            <div className="mt-2">
              <strong>Description:</strong>
              <div>{subscription.description}</div>
            </div>
          </Col>
        </Row>

        <hr />

        <h5>Pricing</h5>
        <Table bordered>
          <thead>
            <tr>
              <th>Plan</th>
              <th>Price</th>
            </tr>
          </thead>
          <tbody>
            <tr>
              <td>7-Day Plan</td>
              <td>₹{subscription.price7}</td>
            </tr>
            <tr>
              <td>15-Day Plan</td>
              <td>₹{subscription.price15}</td>
            </tr>
            <tr>
              <td>30-Day Plan</td>
              <td>₹{subscription.price30}</td>
            </tr>
          </tbody>
        </Table>

        <h5 className="mt-3">Meal Plan (7 Days)</h5>
        <Table bordered>
          <tbody>
            <tr><td><strong>Day 1</strong></td><td>{subscription.day1}</td></tr>
            <tr><td><strong>Day 2</strong></td><td>{subscription.day2}</td></tr>
            <tr><td><strong>Day 3</strong></td><td>{subscription.day3}</td></tr>
            <tr><td><strong>Day 4</strong></td><td>{subscription.day4}</td></tr>
            <tr><td><strong>Day 5</strong></td><td>{subscription.day5}</td></tr>
            <tr><td><strong>Day 6</strong></td><td>{subscription.day6}</td></tr>
            <tr><td><strong>Day 7</strong></td><td>{subscription.day7}</td></tr>
          </tbody>
        </Table>

        {user?.role === 'User' && (
          <Row className="align-items-end g-3">
            <Col md={5}>
              <Form.Group>
                <Form.Label>Select Duration</Form.Label>
                <Form.Select value={durationDays} onChange={(e) => setDurationDays(Number(e.target.value))}>
                  <option value={7}>7 Days</option>
                  <option value={15}>15 Days</option>
                  <option value={30}>30 Days</option>
                </Form.Select>
              </Form.Group>
            </Col>
            <Col md={4}>
              <div className="fw-bold">Payable: ₹{price}</div>
            </Col>
            <Col md={3} className="text-md-end">
              <Button variant="success" disabled={purchasing} onClick={handlePurchase}>
                {purchasing ? 'Processing...' : 'Purchase'}
              </Button>
            </Col>
          </Row>
        )}

        <div className="text-center mt-3">
          <Button variant="secondary" onClick={() => navigate(-1)}>
            Back
          </Button>
        </div>
      </Card>

      {/* Customer Reviews Section */}
      <div className="mt-5">
        <h4 className="mb-4">Customer Reviews</h4>

        {user && user.role === 'User' && (
          <Card className="mb-4 shadow-sm">
            <Card.Body>
              <h5>Write a Review</h5>
              <Form onSubmit={handleReviewSubmit}>
                <Form.Group className="mb-3">
                  <Form.Label>Rating</Form.Label>
                  <StarRating
                    rating={newReview.rating}
                    interactive
                    onRatingChange={(r) => setNewReview({ ...newReview, rating: r })}
                  />
                </Form.Group>
                <Form.Group className="mb-3">
                  <Form.Label>Comments</Form.Label>
                  <Form.Control
                    as="textarea"
                    rows={3}
                    placeholder="Share your experience about this food..."
                    value={newReview.comment}
                    onChange={(e) => setNewReview({ ...newReview, comment: e.target.value })}
                  />
                </Form.Group>
                <Form.Group className="mb-3">
                  <Form.Label>Upload Food Image (Optional)</Form.Label>
                  <Form.Control
                    id="review-image-upload"
                    type="file"
                    accept="image/*"
                    onChange={(e) => setSelectedFile(e.target.files[0])}
                  />
                  {selectedFile && (
                    <div className="mt-2">
                      <small className="text-muted">Selected: {selectedFile.name}</small>
                    </div>
                  )}
                </Form.Group>
                <Button variant="primary" type="submit" disabled={reviewLoading}>
                  {uploading ? 'Uploading image...' : reviewLoading ? 'Submitting...' : 'Submit Review'}
                </Button>
              </Form>
            </Card.Body>
          </Card>
        )}

        {reviews.length === 0 ? (
          <p className="text-muted">No reviews yet. Be the first to review!</p>
        ) : (
          <Carousel
            indicators={reviews.length > 1}
            controls={reviews.length > 1}
            interval={5000}
            className="review-carousel shadow-sm rounded bg-white"
            prevIcon={<FaChevronLeft className="text-dark fs-3" />}
            nextIcon={<FaChevronRight className="text-dark fs-3" />}
          >
            {reviews.map((review) => (
              <Carousel.Item key={review.id}>
                <div className="p-4 text-center" style={{ minHeight: '200px' }}>
                  <Row className="justify-content-center align-items-center">
                    <Col md={review.foodImageUrl ? 7 : 10}>
                      <div className="mb-2">
                        <StarRating rating={review.rating} />
                      </div>
                      <h5 className="mb-3">"{review.comment}"</h5>
                      <div className="text-muted mb-1 fw-bold">
                        - {review.user?.name || 'Anonymous User'}
                      </div>
                      <div className="text-muted small">
                        {new Date(review.createdAt).toLocaleDateString()}
                      </div>
                    </Col>
                    {review.foodImageUrl && (
                      <Col md={3} className="mt-3 mt-md-0 text-center">
                        <img
                          src={review.foodImageUrl}
                          alt="Reviewed Food"
                          className="img-fluid rounded shadow-sm"
                          style={{ maxHeight: '180px', objectFit: 'cover', width: '100%' }}
                          onError={(e) => e.target.style.display = 'none'}
                        />
                      </Col>
                    )}
                  </Row>
                </div>
              </Carousel.Item>
            ))}
          </Carousel>
        )}
      </div>

      <Modal show={showSummary} onHide={() => setShowSummary(false)} centered>
        <Modal.Header closeButton>
          <Modal.Title>Order Summary</Modal.Title>
        </Modal.Header>
        <Modal.Body>
          <div className="mb-3">
            <strong>Plan:</strong> {subscription.name}
          </div>
          <div className="mb-3">
            <strong>Duration:</strong> {durationDays} Days
          </div>
          <Form.Group className="mb-3">
            <Form.Label><strong>Start Date:</strong></Form.Label>
            <Form.Control
              type="date"
              value={startDate}
              min={new Date().toISOString().split('T')[0]}
              onChange={(e) => setStartDate(e.target.value)}
            />
          </Form.Group>
          <div className="mb-3">
            <strong>End Date:</strong> {formattedEndDate}
          </div>

          <h6 className="mt-4 mb-2">Delivery Address</h6>
          <Form.Group className="mb-2">
            <Form.Label className="small mb-1">Address Line</Form.Label>
            <Form.Control
              as="textarea"
              rows={2}
              name="addressLine"
              placeholder="Building, Street, Area"
              value={addressData.addressLine}
              onChange={handleAddressChange}
              required
            />
          </Form.Group>
          <Row>
            <Col md={6}>
              <Form.Group className="mb-2">
                <Form.Label className="small mb-1">City</Form.Label>
                <Form.Control
                  type="text"
                  name="city"
                  placeholder="City"
                  value={addressData.city}
                  onChange={handleAddressChange}
                  required
                />
              </Form.Group>
            </Col>
            <Col md={6}>
              <Form.Group className="mb-2">
                <Form.Label className="small mb-1">State</Form.Label>
                <Form.Control
                  type="text"
                  name="state"
                  placeholder="State"
                  value={addressData.state}
                  onChange={handleAddressChange}
                  required
                />
              </Form.Group>
            </Col>
          </Row>
          <Form.Group className="mb-3">
            <Form.Label className="small mb-1">Pincode</Form.Label>
            <Form.Control
              type="text"
              name="pincode"
              placeholder="6-digit Pincode"
              value={addressData.pincode}
              onChange={handleAddressChange}
              required
            />
          </Form.Group>

          <div className="mt-4 text-center">
            <h3>Total: ₹{price}</h3>
          </div>
        </Modal.Body>
        <Modal.Footer>
          <Button variant="secondary" onClick={() => setShowSummary(false)}>
            Cancel
          </Button>
          <Button variant="success" onClick={confirmPurchase} disabled={purchasing || locating}>
            {purchasing ? 'Processing...' : locating ? 'Detecting Location...' : 'Confirm & Purchase'}
          </Button>
        </Modal.Footer>
      </Modal>
    </Container>
  );
}
