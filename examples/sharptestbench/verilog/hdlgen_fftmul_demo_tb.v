`timescale 1ns/1ps
module hdlgen_fftmul_demo_tb;
    reg clk=0, rst=1, start=0; reg [15:0] a=0, b=0;
    wire done; wire [31:0] product;
    always #5 clk = ~clk;
    hdlgen_fftmul_demo dut(.clk(clk),.rst(rst),.start(start),.a(a),.b(b),.done(done),.product(product));
    integer errors = 0;
    initial begin repeat(2) @(posedge clk); rst = 0;
        @(negedge clk); start = 1; a = 16'd0; b = 16'd0;
        @(posedge clk); @(negedge clk); start = 0; repeat(8) @(posedge clk); #1;
        if (!done || product !== 32'd0) begin $display("FAIL: %0d*%0d got %0d exp 0 done=%0d", a, b, product, done); errors = errors + 1; end
        @(negedge clk); start = 1; a = 16'd1; b = 16'd1;
        @(posedge clk); @(negedge clk); start = 0; repeat(8) @(posedge clk); #1;
        if (!done || product !== 32'd1) begin $display("FAIL: %0d*%0d got %0d exp 1 done=%0d", a, b, product, done); errors = errors + 1; end
        @(negedge clk); start = 1; a = 16'd13; b = 16'd29;
        @(posedge clk); @(negedge clk); start = 0; repeat(8) @(posedge clk); #1;
        if (!done || product !== 32'd377) begin $display("FAIL: %0d*%0d got %0d exp 377 done=%0d", a, b, product, done); errors = errors + 1; end
        @(negedge clk); start = 1; a = 16'd255; b = 16'd255;
        @(posedge clk); @(negedge clk); start = 0; repeat(8) @(posedge clk); #1;
        if (!done || product !== 32'd65025) begin $display("FAIL: %0d*%0d got %0d exp 65025 done=%0d", a, b, product, done); errors = errors + 1; end
        @(negedge clk); start = 1; a = 16'd4660; b = 16'd22136;
        @(posedge clk); @(negedge clk); start = 0; repeat(8) @(posedge clk); #1;
        if (!done || product !== 32'd103153760) begin $display("FAIL: %0d*%0d got %0d exp 103153760 done=%0d", a, b, product, done); errors = errors + 1; end
        @(negedge clk); start = 1; a = 16'd65535; b = 16'd65535;
        @(posedge clk); @(negedge clk); start = 0; repeat(8) @(posedge clk); #1;
        if (!done || product !== 32'd4294836225) begin $display("FAIL: %0d*%0d got %0d exp 4294836225 done=%0d", a, b, product, done); errors = errors + 1; end
        if (errors == 0) $display("PASS: hdlgen_fftmul_demo (6 products)"); else $fatal(1); $finish; end
endmodule
